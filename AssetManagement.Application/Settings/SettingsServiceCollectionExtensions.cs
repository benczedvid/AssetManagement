using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Settings.GetSettingChanges;
using AssetManagement.Application.Settings.GetSettingSection;
using AssetManagement.Application.Settings.GetSettingSections;
using AssetManagement.Application.Settings.RunScheduledJob;
using AssetManagement.Application.Settings.Runtime;
using AssetManagement.Application.Settings.UpdateSettingSection;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Application.Users.SynchronizeEntraUsers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Settings;

public static class SettingsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the runtime-editable settings: the database overrides of the
    /// allow-listed options classes and the settings handlers.
    /// </summary>
    public static IServiceCollection AddApplicationSettings(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ApplicationSettingsCache>();

        AddSection<StartOfDayAssetReportOptions>(services);
        AddSection<EndOfDayAssetReportOptions>(services);
        AddSection<OverdueAssetReportOptions>(services);
        AddSection<StoreAssetDiscrepancyReportOptions>(services);
        AddSection<InventoryOptions>(services);
        AddSection<SynchronizeEntraUsersOptions>(services);
        AddSection<SynchronizeMdmDevicesOptions>(services);

        services.AddScoped<ApplicationSettingsInitializer>();
        services.AddScoped<SettingSectionResponseBuilder>();
        services.AddScoped<GetSettingSectionsHandler>();
        services.AddScoped<GetSettingSectionHandler>();
        services.AddScoped<UpdateSettingSectionHandler>();
        services.AddScoped<RunScheduledJobHandler>();
        services.AddScoped<GetSettingChangesHandler>();

        return services;
    }

    private static void AddSection<TOptions>(IServiceCollection services)
        where TOptions : class, new()
    {
        services.AddSingleton<DatabaseSettingsOptionsSetup<TOptions>>();
        services.AddSingleton<IPostConfigureOptions<TOptions>>(serviceProvider =>
            serviceProvider.GetRequiredService<DatabaseSettingsOptionsSetup<TOptions>>());
        services.AddSingleton<IOptionsChangeTokenSource<TOptions>>(serviceProvider =>
            serviceProvider.GetRequiredService<DatabaseSettingsOptionsSetup<TOptions>>());
        services.AddSingleton<ISettingsSectionAccessor, SettingsSectionAccessor<TOptions>>();
    }
}
