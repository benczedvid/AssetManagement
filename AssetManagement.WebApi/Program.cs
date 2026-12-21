using AssetManagement.Application;
using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Infrastructure;
using AssetManagement.WebApi.Authentication;
using AssetManagement.WebApi.DependencyInjection;
using AssetManagement.WebApi.ExceptionHandling;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using AssetManagement.Application.DeviceTelemetry;
using Microsoft.Identity.Web;
using System.Text.Json.Serialization;
using AssetManagement.WebApi.BackgroundJobs;
using Quartz;
using AssetManagement.Application.Common.Interfaces.Settings;

var builder = WebApplication.CreateBuilder(args);

const string AngularCorsPolicy = "AngularClient";

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddHealthChecks();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(
    options =>
    {
        builder.Configuration.Bind("AzureAd", options);
        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "roles";
        options.TokenValidationParameters.NameClaimType = "name";
    },
    options =>
    {
        builder.Configuration.Bind("AzureAd", options);
    }
    );

// The device agent app (battery status) authenticates with an API key, only on its own endpoints.
builder.Services
    .AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, DeviceApiKeyAuthenticationHandler>(
        DeviceApiKeyAuthenticationHandler.AuthenticationScheme,
        _ => { });
builder.Services.AddOptions<DeviceApiKeyOptions>().Bind(builder.Configuration.GetSection(DeviceApiKeyOptions.SectionName));
builder.Services.AddOptions<DeviceTelemetryOptions>().Bind(builder.Configuration.GetSection(DeviceTelemetryOptions.SectionName));
AddDailyAssetReportOptions<StartOfDayAssetReportOptions>(builder.Services, builder.Configuration, StartOfDayAssetReportOptions.SectionName);
AddDailyAssetReportOptions<EndOfDayAssetReportOptions>(builder.Services, builder.Configuration, EndOfDayAssetReportOptions.SectionName);
builder.Services.AddOptions<OverdueAssetReportOptions>().Bind(builder.Configuration.GetSection(OverdueAssetReportOptions.SectionName))
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.CronExpression),
        "OverdueAssetReport:CronExpression is required when the report is enabled.")
    .Validate(options => !options.Enabled || options.MinimumUnreturnedDays > 0,
        "OverdueAssetReport:MinimumUnreturnedDays must be greater than zero.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.TimeZoneId),
        "OverdueAssetReport:TimeZoneId is required when the report is enabled.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.Subject),
        "OverdueAssetReport:Subject is required when the report is enabled.")
    .Validate(options => !options.Enabled || !options.TestMode || !string.IsNullOrWhiteSpace(options.TestRecipientAddress),
        "OverdueAssetReport:TestRecipientAddress is required when test mode is enabled.")
    .Validate(options => !options.Enabled || options.TestMode || options.RecipientAddresses is
            {
                Length: > 0
            },
        "OverdueAssetReport:RecipientAddresses must contain at least one address when the report is enabled outside test mode.")
    .ValidateOnStart();
builder.Services.AddOptions<StoreAssetDiscrepancyReportOptions>().Bind(builder.Configuration.GetSection(StoreAssetDiscrepancyReportOptions.SectionName))
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.CronExpression),
        "StoreAssetDiscrepancyReport:CronExpression is required when the report is enabled.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.TimeZoneId),
        "StoreAssetDiscrepancyReport:TimeZoneId is required when the report is enabled.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.Subject),
        "StoreAssetDiscrepancyReport:Subject is required when the report is enabled.")
    .Validate(options => !options.Enabled || !options.TestMode || !string.IsNullOrWhiteSpace(options.TestRecipientAddress),
        "StoreAssetDiscrepancyReport:TestRecipientAddress is required when test mode is enabled.")
    .Validate(options => !options.Enabled || options.TestMode || options.RecipientAddresses is
            {
                Length: > 0
            },
        "StoreAssetDiscrepancyReport:RecipientAddresses must contain at least one address when the report is enabled outside test mode.")
    .ValidateOnStart();
builder.Services.AddOptions<InventoryOptions>().Bind(builder.Configuration.GetSection(InventoryOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.TimeZoneId),
        "Inventories:TimeZoneId is required.")
    .Validate(options => !options.NotificationsEnabled || !string.IsNullOrWhiteSpace(options.ReminderCronExpression),
        "Inventories:ReminderCronExpression is required when notifications are enabled.")
    .Validate(options => options.ReminderDaysBeforeDueDate >= 0,
        "Inventories:ReminderDaysBeforeDueDate cannot be negative.")
    .Validate(options => !options.NotificationsEnabled || !options.TestMode || !string.IsNullOrWhiteSpace(options.TestRecipientAddress),
        "Inventories:TestRecipientAddress is required when test mode is enabled.")
    .Validate(options => !options.NotificationsEnabled || options.TestMode
            || options.StoreRecipientAddressesTemplate is { Length: > 0 } || options.RecipientAddresses is { Length: > 0 },
        "Inventories needs at least one recipient address when notifications are enabled outside test mode.")
    .ValidateOnStart();
builder.Services.AddAssetManagementAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        AngularCorsPolicy,
        policy =>
        {
            policy
                .WithOrigins("http://localhost:4200")
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

// Every job is registered, enabled or not. The triggers are created from the current
// settings (stored in the database and editable in the app) and are rebuilt on every change.
builder.Services.AddQuartz(quartz => quartz.AddScheduledJobs());
builder.Services.AddSingleton<QuartzScheduledJobService>();
builder.Services.AddSingleton<IScheduledJobService>(serviceProvider => serviceProvider.GetRequiredService<QuartzScheduledJobService>());
builder.Services.AddSingleton<IScheduleSynchronizer>(serviceProvider => serviceProvider.GetRequiredService<QuartzScheduledJobService>());
builder.Services.AddHostedService<ScheduledJobSynchronizationService>();
builder.Services.AddQuartzHostedService(
    options =>
    {
        options.WaitForJobsToComplete = true;
    });

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "AssetManagement API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle ="AssetManagement API";
    });
    app.UseHttpsRedirection();
    app.UseCors(AngularCorsPolicy);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();

static void AddDailyAssetReportOptions<TOptions>(IServiceCollection services, IConfiguration configuration, string sectionName)
    where TOptions : DailyAssetReportOptions
{
    services.AddOptions<TOptions>()
        .Bind(configuration.GetSection(sectionName))
        .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.CronExpression),
            $"{sectionName}:CronExpression is required when the report is enabled.")
        .Validate(options => !options.Enabled || options.TestMode || options.RecipientAddressesTemplate is { Length: > 0 },
            $"{sectionName}:RecipientAddressesTemplate must contain at least one address when the report is enabled outside test mode.")
        .Validate(options => !options.Enabled || !options.TestMode || options.TestRecipientAddressesTemplate is { Length: > 0 },
            $"{sectionName}:TestRecipientAddressesTemplate must contain at least one address when test mode is enabled.")
        .ValidateOnStart();
}

public partial class Program;