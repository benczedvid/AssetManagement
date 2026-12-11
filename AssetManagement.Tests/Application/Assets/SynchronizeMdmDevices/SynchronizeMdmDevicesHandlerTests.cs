using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagement.Tests.Application.Assets.SynchronizeMdmDevices;

[TestClass]
public sealed class SynchronizeMdmDevicesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 2, 0, 0, TimeSpan.Zero);

    private FakeAssetRepository _assetRepository = null!;
    private FakeAssetMdmDeviceRepository _mdmDeviceRepository = null!;
    private FakeAssetHistoryRepository _historyRepository = null!;
    private FakeMdmProvider _mdmProvider = null!;
    private FakeMdmSynchronizationStateRepository _stateRepository = null!;
    private MdmSynchronizationLock _synchronizationLock = null!;
    private SynchronizeMdmDevicesHandler _handler = null!;

    [TestInitialize]
    public void Initialize()
    {
        _assetRepository = new FakeAssetRepository();
        _mdmDeviceRepository = new FakeAssetMdmDeviceRepository();
        _historyRepository = new FakeAssetHistoryRepository();
        _mdmProvider = new FakeMdmProvider { Name = "Intune" };
        _stateRepository = new FakeMdmSynchronizationStateRepository();
        _synchronizationLock = new MdmSynchronizationLock();

        _handler = new SynchronizeMdmDevicesHandler(
            _mdmProvider,
            _assetRepository,
            _mdmDeviceRepository,
            _historyRepository,
            _stateRepository,
            _synchronizationLock,
            new FixedTimeProvider(Now),
            NullLogger<SynchronizeMdmDevicesHandler>.Instance);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Link_By_Serial_Number_And_Update_The_Operating_System()
    {
        var asset = await AddAssetAsync("sn-001", imei: null, os: "Android", version: "11");
        _mdmProvider.WithDevice(Device("d1", serialNumber: " SN-001 ", version: "13"));

        var result = await _handler.HandleAsync();

        Assert.AreEqual(new SynchronizeMdmDevicesResult(false, 1, 1, 0, 1), result);
        Assert.AreEqual("Android", asset.OperatingSystem);
        Assert.AreEqual("13", asset.OperatingSystemVersion);

        var link = _mdmDeviceRepository.Devices.Single();
        Assert.AreEqual(asset.Id, link.AssetId);
        Assert.AreEqual("Intune", link.Provider);
        Assert.AreEqual("d1", link.DeviceId);

        var history = _historyRepository.AssetHistories.Single();
        Assert.AreEqual(SynchronizeMdmDevicesHandler.HistoryAction, history.Action);
        Assert.AreEqual(nameof(Asset.OperatingSystemVersion), history.PropertyName);
        Assert.AreEqual("11", history.OldValue);
        Assert.AreEqual("13", history.NewValue);
        Assert.AreEqual("Intune szinkron", history.ChangedByUserName);
        Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Fall_Back_To_Imei()
    {
        var asset = await AddAssetAsync("SN-A", imei: "356938035643809", os: null, version: null);
        _mdmProvider.WithDevice(Device("d1", serialNumber: "OTHER", imei: "356938035643809", os: "Android", version: "14"));

        await _handler.HandleAsync();

        Assert.AreEqual("d1", _mdmDeviceRepository.Devices.Single().DeviceId);
        Assert.AreEqual("Android", asset.OperatingSystem);
        Assert.AreEqual("14", asset.OperatingSystemVersion);
        Assert.HasCount(2, _historyRepository.AssetHistories);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Pick_The_Last_Synchronized_Device_When_Several_Match()
    {
        await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider
            .WithDevice(Device("old", serialNumber: "SN-1", lastSync: Now.AddDays(-30)))
            .WithDevice(Device("new", serialNumber: "SN-1", lastSync: Now.AddHours(-1)));

        await _handler.HandleAsync();

        Assert.AreEqual("new", _mdmDeviceRepository.Devices.Single().DeviceId);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Not_Record_History_When_Nothing_Changed()
    {
        await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", version: "13"));

        var result = await _handler.HandleAsync();

        Assert.AreEqual(0, result.UpdatedAssetCount);
        Assert.AreEqual(1, result.LinkedAssetCount);
        Assert.IsEmpty(_historyRepository.AssetHistories);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Not_Clear_Data_When_The_Mdm_Value_Is_Empty()
    {
        var asset = await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", os: null, version: " "));

        await _handler.HandleAsync();

        Assert.AreEqual("Android", asset.OperatingSystem);
        Assert.AreEqual("13", asset.OperatingSystemVersion);
        Assert.IsEmpty(_historyRepository.AssetHistories);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Store_The_Last_Check_In_Time_Without_History()
    {
        var asset = await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        var lastSync = new DateTimeOffset(2026, 12, 7, 23, 15, 0, TimeSpan.FromHours(1));
        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", version: "13", lastSync: lastSync));

        var result = await _handler.HandleAsync();

        Assert.AreEqual(new DateTime(2026, 12, 7, 22, 15, 0, DateTimeKind.Utc), asset.LastCheckInTime);
        Assert.AreEqual(DateTimeKind.Utc, asset.LastCheckInTime!.Value.Kind);
        Assert.AreEqual(0, result.UpdatedAssetCount);
        Assert.IsEmpty(_historyRepository.AssetHistories);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Keep_The_Last_Check_In_Time_When_The_Mdm_Value_Is_Empty()
    {
        var asset = await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", lastSync: Now.AddHours(-2)));
        await _handler.HandleAsync();

        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", lastSync: null));
        await _handler.HandleAsync();

        Assert.AreEqual(Now.AddHours(-2).UtcDateTime, asset.LastCheckInTime);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Unlink_When_The_Device_Is_Gone()
    {
        var asset = await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        var link = AssetMdmDevice.Create(asset.Id, "Intune");
        link.LinkDevice("gone", "PDT", "Android", Now.UtcDateTime.AddDays(-2));
        _mdmDeviceRepository.Seed(link);

        var result = await _handler.HandleAsync();

        Assert.AreEqual(1, result.UnlinkedAssetCount);
        Assert.IsNull(link.DeviceId);
        Assert.AreEqual("Android", asset.OperatingSystem);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Reuse_The_Existing_Link()
    {
        var asset = await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        var link = AssetMdmDevice.Create(asset.Id, "Intune");
        link.LinkDevice("old", null, null, Now.UtcDateTime.AddDays(-2));
        _mdmDeviceRepository.Seed(link);
        _mdmProvider.WithDevice(Device("new", serialNumber: "SN-1"));

        await _handler.HandleAsync();

        Assert.HasCount(1, _mdmDeviceRepository.Devices);
        Assert.AreEqual("new", link.DeviceId);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Skip_When_No_Provider_Is_Configured()
    {
        await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider.IsEnabled = false;

        var result = await _handler.HandleAsync();

        Assert.IsTrue(result.Skipped);
        Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Propagate_Mdm_Errors_Without_Saving()
    {
        await AddAssetAsync("SN-1", imei: null, os: "Android", version: "13");
        _mdmProvider.GetAllException = new MdmProviderException("forbidden", 403);

        await Assert.ThrowsExactlyAsync<MdmProviderException>(() => _handler.HandleAsync());

        Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Store_The_Time_And_Counts_Of_A_Successful_Run()
    {
        await AddAssetAsync("SN-1", imei: null, os: "Android", version: "11");
        _mdmProvider.WithDevice(Device("d1", serialNumber: "SN-1", version: "13"));

        await _handler.HandleAsync("Teszt Elek");

        var state = _stateRepository.States.Single();
        Assert.AreEqual("Intune", state.Provider);
        Assert.AreEqual(Now.UtcDateTime, state.LastRunAtUtc);
        Assert.AreEqual(Now.UtcDateTime, state.LastSuccessfulRunAtUtc);
        Assert.IsTrue(state.LastRunSucceeded);
        Assert.AreEqual("Teszt Elek", state.LastRunStartedBy);
        Assert.IsNull(state.LastErrorMessage);
        Assert.AreEqual(1, state.DeviceCount);
        Assert.AreEqual(1, state.LinkedAssetCount);
        Assert.AreEqual(1, state.UpdatedAssetCount);
        Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Reuse_The_Existing_State()
    {
        var state = MdmSynchronizationState.Create("Intune");
        state.RegisterSuccess(Now.UtcDateTime.AddDays(-1), "Valaki", 5, 5, 0, 1);
        _stateRepository.Seed(state);

        await _handler.HandleAsync();

        Assert.HasCount(1, _stateRepository.States);
        Assert.AreEqual(Now.UtcDateTime, state.LastRunAtUtc);
        Assert.IsNull(state.LastRunStartedBy);
        Assert.AreEqual(0, state.DeviceCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Store_The_Failure_And_Keep_The_Last_Successful_Run()
    {
        var state = MdmSynchronizationState.Create("Intune");
        var lastSuccess = Now.UtcDateTime.AddDays(-1);
        state.RegisterSuccess(lastSuccess, null, 5, 4, 0, 1);
        _stateRepository.Seed(state);
        _mdmProvider.GetAllException = new MdmProviderException("forbidden", 403);

        await Assert.ThrowsExactlyAsync<MdmProviderException>(() => _handler.HandleAsync("Teszt Elek"));

        Assert.IsFalse(state.LastRunSucceeded);
        Assert.AreEqual(Now.UtcDateTime, state.LastRunAtUtc);
        Assert.AreEqual(lastSuccess, state.LastSuccessfulRunAtUtc);
        Assert.AreEqual(5, state.DeviceCount);
        StringAssert.Contains(state.LastErrorMessage, "HTTP 403");
        Assert.AreEqual(1, _stateRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Refuse_A_Second_Run_While_One_Is_In_Progress()
    {
        using var running = _synchronizationLock.TryAcquire();

        await Assert.ThrowsExactlyAsync<MdmSynchronizationAlreadyRunningException>(() => _handler.HandleAsync());

        Assert.IsEmpty(_stateRepository.States);
        Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Release_The_Lock_After_A_Run()
    {
        await _handler.HandleAsync();

        Assert.IsFalse(_synchronizationLock.IsRunning);
        await _handler.HandleAsync();
        Assert.AreEqual(2, _assetRepository.SaveChangesCallCount);
    }

    private async Task<Asset> AddAssetAsync(string serialNumber, string? imei, string? os, string? version)
    {
        var asset = new AssetBuilder()
            .WithAssetType(AssetType.PDT)
            .WithSerialNumber(serialNumber)
            .WithImei(imei)
            .WithOperatingSystem(os)
            .WithOperatingSystemVersion(version)
            .Build();

        await _assetRepository.AddAsync(asset);

        return asset;
    }

    private static MdmDevice Device(
        string deviceId,
        string? serialNumber,
        string? imei = null,
        string? os = "Android",
        string? version = "13",
        DateTimeOffset? lastSync = null) =>
        new(deviceId, $"PDT-{deviceId}", serialNumber, os, MdmRingAvailability.Available, version, imei, lastSync);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
