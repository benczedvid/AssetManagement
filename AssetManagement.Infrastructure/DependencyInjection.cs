using AssetManagement.Application.Common.Interfaces.AssetHistories;
using AssetManagement.Application.Common.Interfaces.AssetMovements;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.CaseNumbers;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Common.Interfaces.Employees;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Packages;
using AssetManagement.Application.Common.Interfaces.ServiceCases;
using AssetManagement.Application.Common.Interfaces.ServiceDesk;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Common.Interfaces.Contacts;
using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Infrastructure.Settings;
using AssetManagement.Application.Common.Interfaces.Vendors;
using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Application.Common.Interfaces.DeviceTelemetry;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Infrastructure.CaseNumbers;
using AssetManagement.Infrastructure.Email;
using AssetManagement.Infrastructure.Identity;
using AssetManagement.Infrastructure.Identity.UserSynchronization;
using AssetManagement.Infrastructure.Mdm;
using AssetManagement.Infrastructure.Mdm.Intune;
using AssetManagement.Application.Users.SynchronizeEntraUsers;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Infrastructure.Persistence.Repositories;
using AssetManagement.Infrastructure.ServiceDesk;
using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Graph;

namespace AssetManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("AssetManagementDatabase")
            ?? throw new InvalidOperationException("The database connection string is missing.");

        services.AddDbContext<AppDbContext>(
            options => options.UseSqlServer(connectionString));

        services.AddDbContextFactory<AppDbContext>(
            options => options.UseSqlServer(connectionString),
            ServiceLifetime.Scoped);

        // Must be the first hosted service: the others read the settings it loads.
        services.AddHostedService<ApplicationSettingsInitializationService>();

        services.AddScoped<ICaseNumberGenerator, CaseNumberGenerator>();

        RegisterRepositories(services); 
        RegisterMicrosoftGraph(services, configuration);

        services.AddScoped<IEmailSender, MicrosoftGraphEmailSender>();
        services.AddScoped<IEntraUserProfileService, MicrosoftGraphEntraUserProfileService>();
        services.AddScoped<ICurrentApplicationUserResolver, CurrentApplicationUserResolver>();
        services.AddScoped<IAssetOperationExecutor, AssetOperationExecutor>();

        RegisterServiceDesk(services, configuration);
        RegisterEntraUserSynchronization(services, configuration);
        RegisterMdm(services, configuration);

        return services;
    }

    private static void RegisterRepositories(IServiceCollection services)
    {
        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<IStoreAssetTargetRepository, StoreAssetTargetRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IAssetMovementRepository, AssetMovementRepository>();
        services.AddScoped<IUnreturnedEmployeeAssetReportRepository, UnreturnedEmployeeAssetReportRepository>();
        services.AddScoped<IVendorRepository, VendorRepository>();
        services.AddScoped<IAssetCatalogRepository, AssetCatalogRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IAssetHistoryRepository, AssetHistoryRepository>();
        services.AddScoped<IServiceCaseRepository, ServiceCaseRepository>();
        services.AddScoped<IPackageRepository, PackageRepository>();
        services.AddScoped<IServiceDeskRequestClosureOutboxRepository, ServiceDeskRequestClosureOutboxRepository>();
        services.AddScoped<IServiceDeskRequestOutboxRepository, ServiceDeskRequestOutboxRepository>();
        services.AddScoped<IServiceDeskSyncOperationsRepository, ServiceDeskSyncOperationsRepository>();
        services.AddScoped<IServiceDeskNoteOutboxRepository, ServiceDeskNoteOutboxRepository>();
        services.AddScoped<IApplicationSettingRepository, ApplicationSettingRepository>();
        services.AddScoped<IAssetMdmDeviceRepository, AssetMdmDeviceRepository>();
        services.AddScoped<IMdmSynchronizationStateRepository, MdmSynchronizationStateRepository>();
        services.AddScoped<IAssetBatteryReadingRepository, AssetBatteryReadingRepository>();
    }

    private static void RegisterMicrosoftGraph(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MicrosoftGraphEmailOptions>()
            .Bind(configuration.GetSection(MicrosoftGraphEmailOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.TenantId), "MicrosoftGraphEmail:TenantId is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ClientId), "MicrosoftGraphEmail:ClientId is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ClientSecret), "MicrosoftGraphEmail:ClientSecret is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.SendUserPrincipalName), "MicrosoftGraphEmail:SendUserPrincipalName is required.")
            .ValidateOnStart();

        services.AddSingleton<GraphServiceClient>(
            serviceProvider =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<MicrosoftGraphEmailOptions>>()
                    .Value;

                var credential = new ClientSecretCredential(
                    tenantId: options.TenantId,
                    clientId: options.ClientId,
                    clientSecret: options.ClientSecret);

                return new GraphServiceClient(
                    credential,
                    ["https://graph.microsoft.com/.default"]);
            });
    }

    private static void RegisterEntraUserSynchronization(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(SynchronizeEntraUsersOptions.SectionName);

        services.AddOptions<SynchronizeEntraUsersOptions>()
            .Bind(section)
            .Validate(
                options => options.Interval >= TimeSpan.FromMinutes(1),
                "EntraUserSynchronization:Interval must be at least one minute.")
            .ValidateOnStart();

        services.AddOptions<EntraUserSynchronizationGraphOptions>()
            .Bind(section)
            .PostConfigure(options =>
            {
                if (string.IsNullOrWhiteSpace(options.ApplicationClientId))
                {
                    options.ApplicationClientId = configuration["AzureAd:ClientId"] ?? string.Empty;
                }
            });

        services.AddScoped<IEntraUserSyncStateRepository, EntraUserSyncStateRepository>();

        services.AddScoped<IEntraUserDirectory>(serviceProvider =>
        {
            var graphOptions = serviceProvider.GetRequiredService<IOptions<MicrosoftGraphEmailOptions>>().Value;

            // An invalid tenant ID is reported by the synchronization handler when it runs,
            // so that resolving the handler (for example in UsersController) never fails.
            var tenantId = Guid.TryParse(graphOptions.TenantId, out var parsedTenantId)
                ? parsedTenantId
                : Guid.Empty;

            return new MicrosoftGraphEntraUserDirectory(
                serviceProvider.GetRequiredService<GraphServiceClient>(),
                tenantId);
        });

        services.AddScoped<IEntraAppRoleAssignmentReader>(serviceProvider =>
            new MicrosoftGraphAppRoleAssignmentReader(
                serviceProvider.GetRequiredService<GraphServiceClient>(),
                serviceProvider.GetRequiredService<IOptions<EntraUserSynchronizationGraphOptions>>().Value.ApplicationClientId));

        services.AddHostedService<EntraUserSynchronizationBackgroundService>();
    }

    /// <summary>
    /// Registers the MDM provider selected by <c>Mdm:Provider</c> (<c>Intune</c> by default, or <c>None</c>).
    /// </summary>
    /// <remarks>
    /// Another MDM system is added as a new <see cref="IMdmProvider"/> implementation and a new
    /// <c>Mdm:Provider</c> value here; the callers do not change.
    /// </remarks>
    private static void RegisterMdm(IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration.GetSection(MdmOptions.SectionName).Get<MdmOptions>()?.Provider
            ?? MdmOptions.IntuneProviderName;

        if (string.Equals(provider, MdmOptions.NoneProvider, StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IMdmProvider, DisabledMdmProvider>();
            return;
        }

        if (!string.Equals(provider, MdmOptions.IntuneProviderName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Unknown MDM provider '{provider}' in Mdm:Provider. Use '{MdmOptions.IntuneProviderName}' or '{MdmOptions.NoneProvider}'.");
        }

        services.AddOptions<IntuneOptions>()
            .Bind(configuration.GetSection(IntuneOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.GraphBaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps,
                "Mdm:Intune:GraphBaseUrl must be a valid HTTPS URL.")
            .Validate(
                options => options.RingDurationMinutes is >= 1 and <= 60,
                "Mdm:Intune:RingDurationMinutes must be between 1 and 60.")
            .ValidateOnStart();

        // Intune is called with the MicrosoftGraphEmail app registration (validated in RegisterMicrosoftGraph).
        services.AddSingleton<IIntuneAccessTokenProvider, IntuneAccessTokenProvider>();

        services.AddHttpClient<IMdmProvider, IntuneMdmProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddOptions<SynchronizeMdmDevicesOptions>()
            .Bind(configuration.GetSection(SynchronizeMdmDevicesOptions.SectionName))
            .Validate(
                options => options.Interval >= TimeSpan.FromMinutes(1),
                "Mdm:Synchronization:Interval must be at least one minute.")
            .ValidateOnStart();

        services.AddHostedService<MdmDeviceSynchronizationBackgroundService>();
    }

    private static void RegisterServiceDesk(IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ServiceDeskOptions>()
            .Bind(configuration.GetSection(ServiceDeskOptions.SectionName))
            .Validate(
                options =>
                    Uri.TryCreate(
                        options.BaseUrl,
                        UriKind.Absolute,
                        out var uri)
                    && uri.Scheme == Uri.UriSchemeHttps,
                "ServiceDeskPlus:BaseUrl must be a valid HTTPS URL.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "ServiceDeskPlus:ApiKey is required.")
            .ValidateOnStart();

        services.AddHttpClient<IServiceDeskClient, ServiceDeskClient>(
            client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        services.AddScoped<ServiceDeskRequestClosureOutboxProcessor>();
        services.AddScoped<ServiceDeskRequestOutboxProcessor>();
        services.AddScoped<ServiceDeskNoteOutboxProcessor>();
        services.AddHostedService<ServiceDeskSynchronizationBackgroundService>();
    }
}