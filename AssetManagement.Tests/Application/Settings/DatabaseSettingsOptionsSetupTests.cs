using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Settings;
using AssetManagement.Application.Settings.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Application.Settings;

[TestClass]
public sealed class DatabaseSettingsOptionsSetupTests
{
    private static ServiceProvider CreateServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OverdueAssetReport:Enabled"] = "true",
                ["OverdueAssetReport:CronExpression"] = "0 0 12 ? * *",
                ["OverdueAssetReport:RecipientAddresses:0"] = "a@praktiker.hu",
                ["OverdueAssetReport:RecipientAddresses:1"] = "b@praktiker.hu",
                ["OverdueAssetReport:Subject"] = "Tárgy",
                ["AzureAd:ClientId"] = "from-config",
                ["Mdm:Synchronization:Enabled"] = "true",
                ["Mdm:Synchronization:Interval"] = "1.00:00:00",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions<OverdueAssetReportOptions>()
            .Bind(configuration.GetSection(OverdueAssetReportOptions.SectionName))
            .Validate(options => !options.Enabled || options.TestMode || options.RecipientAddresses is { Length: > 0 },
                "OverdueAssetReport:RecipientAddresses must contain at least one address when the report is enabled outside test mode.");
        services.AddOptions<SynchronizeMdmDevicesOptions>()
            .Bind(configuration.GetSection(SynchronizeMdmDevicesOptions.SectionName));
        services.AddApplicationSettings();

        return services.BuildServiceProvider();
    }

    [TestMethod]
    public void Database_Values_Should_Replace_Configuration_Values_And_Lists_As_A_Whole()
    {
        using var services = CreateServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<OverdueAssetReportOptions>>();
        Assert.AreEqual(2, monitor.CurrentValue.RecipientAddresses.Length);

        services.GetRequiredService<ApplicationSettingsCache>().Replace(new Dictionary<string, string?>
        {
            ["OverdueAssetReport:RecipientAddresses"] = """["c@praktiker.hu"]""",
            ["OverdueAssetReport:CronExpression"] = "0 30 6 ? * MON",
        });

        CollectionAssert.AreEqual(new[] { "c@praktiker.hu" }, monitor.CurrentValue.RecipientAddresses);
        Assert.AreEqual("0 30 6 ? * MON", monitor.CurrentValue.CronExpression);
        Assert.AreEqual("Tárgy", monitor.CurrentValue.Subject);
    }

    [TestMethod]
    public void Keys_Outside_The_Allow_List_Should_Be_Ignored()
    {
        using var services = CreateServices();

        services.GetRequiredService<ApplicationSettingsCache>().Replace(new Dictionary<string, string?>
        {
            ["OverdueAssetReport:NotAField"] = "x",
        });

        Assert.AreEqual("0 0 12 ? * *", services.GetRequiredService<IOptionsMonitor<OverdueAssetReportOptions>>().CurrentValue.CronExpression);
    }

    [TestMethod]
    public void Validate_Should_Use_The_Startup_Rules_And_Key_The_Errors_By_Setting()
    {
        using var services = CreateServices();
        var accessor = services.GetServices<ISettingsSectionAccessor>().Single(item => item.Section.Name == OverdueAssetReportOptions.SectionName);
        var proposed = new Dictionary<string, string?>(accessor.GetCurrentValues())
        {
            ["OverdueAssetReport:RecipientAddresses"] = "[]",
        };

        var errors = accessor.Validate(proposed);

        Assert.IsTrue(errors.ContainsKey("OverdueAssetReport:RecipientAddresses"));
        Assert.AreEqual(2, services.GetRequiredService<IOptionsMonitor<OverdueAssetReportOptions>>().CurrentValue.RecipientAddresses.Length);
    }

    [TestMethod]
    public void Database_Values_Should_Override_The_Mdm_Synchronization_Settings()
    {
        using var services = CreateServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<SynchronizeMdmDevicesOptions>>();
        Assert.AreEqual(TimeSpan.FromDays(1), monitor.CurrentValue.Interval);

        services.GetRequiredService<ApplicationSettingsCache>().Replace(new Dictionary<string, string?>
        {
            ["Mdm:Synchronization:Enabled"] = "false",
            ["Mdm:Synchronization:Interval"] = "12:00:00",
        });

        Assert.IsFalse(monitor.CurrentValue.Enabled);
        Assert.AreEqual(TimeSpan.FromHours(12), monitor.CurrentValue.Interval);
    }
}
