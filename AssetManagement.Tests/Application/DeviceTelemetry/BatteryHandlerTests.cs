using AssetManagement.Application.Assets;
using AssetManagement.Application.DeviceTelemetry;
using AssetManagement.Application.DeviceTelemetry.GetAssetBattery;
using AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagement.Tests.Application.DeviceTelemetry;

[TestClass]
public sealed class BatteryHandlerTests
{
    // 2026-12-21 11:00 in Budapest.
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private FakeAssetRepository _assetRepository = null!;
    private FakeAssetBatteryReadingRepository _readingRepository = null!;
    private FakeUserAccessScopeResolver _scopeResolver = null!;
    private TestOptionsMonitor<DeviceTelemetryOptions> _options = null!;
    private Asset _asset = null!;
    private ReportBatteryStatusHandler _reportHandler = null!;
    private GetAssetBatteryHandler _getHandler = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        _assetRepository = new FakeAssetRepository();
        _readingRepository = new FakeAssetBatteryReadingRepository();
        _scopeResolver = new FakeUserAccessScopeResolver();
        _options = new TestOptionsMonitor<DeviceTelemetryOptions>(new DeviceTelemetryOptions { BatteryReadingRetentionDays = 30 });

        _asset = new AssetBuilder().WithAssetType(AssetType.PDT).WithSerialNumber("SN-001").Build();
        await _assetRepository.AddAsync(_asset);

        var timeProvider = new FixedTimeProvider(Now);

        _reportHandler = new ReportBatteryStatusHandler(
            _assetRepository, _readingRepository, _options, timeProvider, NullLogger<ReportBatteryStatusHandler>.Instance);
        _getHandler = new GetAssetBatteryHandler(_assetRepository, _readingRepository, _scopeResolver, _options, timeProvider);
    }

    [TestMethod]
    public async Task Report_Should_Store_A_Reading_For_The_Asset_With_The_Serial_Number()
    {
        var response = await _reportHandler.HandleAsync(Request(" SN-001 ", Now.AddMinutes(-5), level: 80));

        Assert.AreEqual(_asset.Id, response.AssetId);
        Assert.HasCount(1, _readingRepository.Readings);
        Assert.AreEqual(80, _readingRepository.Readings[0].LevelPercent);
        Assert.AreEqual(Now.UtcDateTime.AddMinutes(-5), _readingRepository.Readings[0].RecordedAtUtc);
        Assert.AreEqual(BatteryHealth.Unknown, _readingRepository.Readings[0].Health);
    }

    [TestMethod]
    public async Task Report_Should_Throw_For_An_Unknown_Serial_Number()
    {
        await Assert.ThrowsExactlyAsync<AssetNotFoundException>(() => _reportHandler.HandleAsync(Request("NOPE", Now, 50)));
    }

    [TestMethod]
    public async Task Report_Should_Throw_Without_Serial_Number()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _reportHandler.HandleAsync(Request(" ", Now, 50)));
    }

    [TestMethod]
    public async Task Report_Should_Delete_The_Readings_Older_Than_The_Retention()
    {
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddDays(-40), 50));
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddDays(-1), 60));

        Assert.HasCount(1, _readingRepository.Readings);
        Assert.AreEqual(60, _readingRepository.Readings[0].LevelPercent);
    }

    [TestMethod]
    public async Task Get_Should_Return_The_Latest_Reading_And_Daily_Points()
    {
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddDays(-1).AddHours(-1), 90, health: 88));
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddDays(-1), 40, health: 87));
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddMinutes(-10), 70, health: 86));

        var response = await _getHandler.HandleAsync(_asset.Id, 7);

        Assert.IsNotNull(response.Latest);
        Assert.AreEqual(70, response.Latest.LevelPercent);
        Assert.HasCount(2, response.Days);
        Assert.AreEqual(new DateOnly(2026, 12, 20), response.Days[0].Date);
        Assert.AreEqual(40, response.Days[0].MinimumLevelPercent);
        Assert.AreEqual(90, response.Days[0].MaximumLevelPercent);
        Assert.AreEqual(87, response.Days[0].HealthPercent);
        Assert.AreEqual(2, response.Days[0].ReadingCount);
        Assert.AreEqual(new DateOnly(2026, 12, 21), response.Days[1].Date);
    }

    [TestMethod]
    public async Task Get_Should_Leave_Out_The_Days_Before_The_Period()
    {
        await _reportHandler.HandleAsync(Request("SN-001", Now.AddDays(-10), 50));

        var response = await _getHandler.HandleAsync(_asset.Id, 7);

        Assert.IsNotNull(response.Latest);
        Assert.IsEmpty(response.Days);
    }

    [TestMethod]
    public async Task Get_Should_Return_Empty_Data_When_The_Device_Has_Not_Reported()
    {
        var response = await _getHandler.HandleAsync(_asset.Id);

        Assert.IsNull(response.Latest);
        Assert.IsEmpty(response.Days);
    }

    [TestMethod]
    public async Task Get_Should_Reject_Store_Scoped_Users()
    {
        _scopeResolver.SetStoreScope(_asset.AssignedStoreId);

        await Assert.ThrowsExactlyAsync<AssetNotFoundException>(() => _getHandler.HandleAsync(_asset.Id));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(GetAssetBatteryHandler.MaximumDays + 1)]
    public async Task Get_Should_Reject_An_Invalid_Number_Of_Days(int days)
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _getHandler.HandleAsync(_asset.Id, days));
    }

    [TestMethod]
    public async Task Get_Should_Throw_For_An_Unknown_Asset()
    {
        await Assert.ThrowsExactlyAsync<AssetNotFoundException>(() => _getHandler.HandleAsync(Guid.NewGuid()));
    }

    private static ReportBatteryStatusRequest Request(string serialNumber, DateTimeOffset recordedAt, int level, int? health = null) => new(
        serialNumber,
        recordedAt,
        level,
        BatteryChargingState.Discharging,
        BatteryPowerSource.None,
        Health: null,
        TemperatureCelsius: 30m,
        VoltageMillivolts: 4000,
        HealthPercent: health,
        CycleCount: null,
        CycleCountSource: null,
        RatedCapacityMah: null,
        PresentCapacityMah: null,
        PresentChargeMah: null,
        TotalCumulativeChargeMah: null,
        DecommissionStatus: null,
        BatterySerialNumber: null,
        BatteryPartNumber: null,
        BatteryManufactureDate: null,
        DeviceManufacturer: "Zebra Technologies",
        DeviceModel: "TC57",
        AgentVersion: "1.0.0");

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
