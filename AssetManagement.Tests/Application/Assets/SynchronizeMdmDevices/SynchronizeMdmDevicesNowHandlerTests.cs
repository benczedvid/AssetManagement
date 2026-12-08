using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagement.Tests.Application.Assets.SynchronizeMdmDevices;

[TestClass]
public sealed class SynchronizeMdmDevicesNowHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 30, 0, TimeSpan.Zero);

    private FakeAssetRepository _assetRepository = null!;
    private FakeMdmProvider _mdmProvider = null!;
    private FakeMdmSynchronizationStateRepository _stateRepository = null!;
    private MdmSynchronizationLock _synchronizationLock = null!;
    private TestOptionsMonitor<SynchronizeMdmDevicesOptions> _options = null!;
    private GetMdmSynchronizationStatusHandler _statusHandler = null!;
    private SynchronizeMdmDevicesNowHandler _handler = null!;

    [TestInitialize]
    public void Initialize()
    {
        _assetRepository = new FakeAssetRepository();
        _mdmProvider = new FakeMdmProvider { Name = "Intune" };
        _stateRepository = new FakeMdmSynchronizationStateRepository();
        _synchronizationLock = new MdmSynchronizationLock();
        _options = new TestOptionsMonitor<SynchronizeMdmDevicesOptions>(new SynchronizeMdmDevicesOptions());

        var currentUserResolver = new FakeCurrentApplicationUserResolver();
        currentUserResolver.SetCurrentUser(new ApplicationUserBuilder()
            .AsApplicationAdministrator()
            .WithDisplayName("Teszt Elek")
            .Build());

        var synchronizeHandler = new SynchronizeMdmDevicesHandler(
            _mdmProvider,
            _assetRepository,
            new FakeAssetMdmDeviceRepository(),
            new FakeAssetHistoryRepository(),
            _stateRepository,
            _synchronizationLock,
            new FixedTimeProvider(Now),
            NullLogger<SynchronizeMdmDevicesHandler>.Instance);

        _statusHandler = new GetMdmSynchronizationStatusHandler(_mdmProvider, _stateRepository, _synchronizationLock, _options);

        _handler = new SynchronizeMdmDevicesNowHandler(
            _mdmProvider,
            synchronizeHandler,
            _statusHandler,
            currentUserResolver,
            NullLogger<SynchronizeMdmDevicesNowHandler>.Instance);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Run_The_Synchronization_And_Return_The_Last_Sync_Time()
    {
        await _assetRepository.AddAsync(new AssetBuilder().WithAssetType(AssetType.PDT).WithSerialNumber("SN-1").Build());
        _mdmProvider.WithDevice(new MdmDevice("d1", "PDT-1", "SN-1", "Android", MdmRingAvailability.Available, "14", null, null));

        var status = await _handler.HandleAsync();

        Assert.IsTrue(status.LastRunSucceeded);
        Assert.AreEqual(Now, status.LastRunAtUtc);
        Assert.AreEqual(TimeSpan.Zero, status.LastRunAtUtc!.Value.Offset);
        Assert.AreEqual(Now, status.LastSuccessfulRunAtUtc);
        Assert.AreEqual("Teszt Elek", status.LastRunStartedBy);
        Assert.AreEqual(1, status.DeviceCount);
        Assert.AreEqual(1, status.LinkedAssetCount);
        Assert.IsFalse(status.IsRunning);
        Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Return_The_Mdm_Error_In_The_Status()
    {
        _mdmProvider.GetAllException = new MdmProviderException("unreachable");

        var status = await _handler.HandleAsync();

        Assert.IsFalse(status.LastRunSucceeded);
        Assert.AreEqual(Now, status.LastRunAtUtc);
        Assert.IsNull(status.LastSuccessfulRunAtUtc);
        Assert.AreEqual("A(z) Intune nem érhető el.", status.LastErrorMessage);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Refuse_When_No_Provider_Is_Configured()
    {
        _mdmProvider.IsEnabled = false;

        await Assert.ThrowsExactlyAsync<MdmIntegrationDisabledException>(() => _handler.HandleAsync());

        Assert.IsEmpty(_stateRepository.States);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Refuse_While_Another_Run_Is_In_Progress()
    {
        using var running = _synchronizationLock.TryAcquire();

        await Assert.ThrowsExactlyAsync<MdmSynchronizationAlreadyRunningException>(() => _handler.HandleAsync());
    }

    [TestMethod]
    public async Task Status_Should_Show_The_Settings_And_No_Run_Before_The_First_Synchronization()
    {
        _options.Set(new SynchronizeMdmDevicesOptions { Enabled = true, Interval = TimeSpan.FromHours(12) });

        var status = await _statusHandler.HandleAsync();

        Assert.AreEqual("Intune", status.Provider);
        Assert.IsTrue(status.IntegrationEnabled);
        Assert.IsTrue(status.ScheduledSynchronizationEnabled);
        Assert.AreEqual(720, status.IntervalMinutes);
        Assert.IsNull(status.LastRunAtUtc);
        Assert.IsNull(status.LastRunSucceeded);
    }

    [TestMethod]
    public async Task Status_Should_Show_The_Integration_As_Off_Without_A_Provider()
    {
        _mdmProvider.IsEnabled = false;
        _mdmProvider.Name = "None";

        var status = await _statusHandler.HandleAsync();

        Assert.IsFalse(status.IntegrationEnabled);
        Assert.IsFalse(status.ScheduledSynchronizationEnabled);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
