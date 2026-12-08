using AssetManagement.Application.Assets;
using AssetManagement.Application.Assets.RingAssetDevice;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagement.Tests.Application.Assets.RingAssetDevice;

[TestClass]
public sealed class RingAssetDeviceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private FakeAssetRepository _assetRepository = null!;
    private FakeAssetMdmDeviceRepository _mdmDeviceRepository = null!;
    private FakeUserAccessScopeResolver _scopeResolver = null!;
    private FakeCurrentApplicationUserResolver _currentUserResolver = null!;
    private FakeMdmProvider _mdmProvider = null!;
    private ApplicationUser _currentUser = null!;
    private Asset _asset = null!;
    private RingAssetDeviceHandler _handler = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        _assetRepository = new FakeAssetRepository();
        _mdmDeviceRepository = new FakeAssetMdmDeviceRepository();
        _scopeResolver = new FakeUserAccessScopeResolver();
        _currentUserResolver = new FakeCurrentApplicationUserResolver();
        _mdmProvider = new FakeMdmProvider();

        _currentUser = new ApplicationUserBuilder().AsApplicationAdministrator().Build();
        _currentUserResolver.SetCurrentUser(_currentUser);

        _asset = new AssetBuilder()
            .WithAssetType(AssetType.PDT)
            .WithSerialNumber("SN-001")
            .WithImei("356938035643809")
            .Build();
        await _assetRepository.AddAsync(_asset);

        _handler = new RingAssetDeviceHandler(
            _assetRepository,
            _mdmDeviceRepository,
            _scopeResolver,
            _currentUserResolver,
            _mdmProvider,
            new FixedTimeProvider(Now),
            NullLogger<RingAssetDeviceHandler>.Instance);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Throw_When_AssetId_Is_Empty()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _handler.HandleAsync(Guid.Empty));
    }

    [TestMethod]
    public async Task HandleAsync_Should_Throw_When_Asset_Does_Not_Exist()
    {
        await Assert.ThrowsExactlyAsync<AssetNotFoundException>(() => _handler.HandleAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task HandleAsync_Should_Throw_When_Asset_Is_In_Another_Store_For_A_Store_User()
    {
        _scopeResolver.SetStoreScope(Guid.NewGuid());
        _mdmProvider.WithDevice(AndroidDevice("d1"));

        await Assert.ThrowsExactlyAsync<AssetNotFoundException>(() => _handler.HandleAsync(_asset.Id));

        Assert.IsEmpty(_mdmProvider.RungDeviceIds);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Ring_Asset_Of_Own_Store_For_A_Store_User()
    {
        _scopeResolver.SetStoreScope(_asset.AssignedStoreId);
        _mdmProvider.WithDevice(AndroidDevice("d1"));

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.Sent, response.Outcome);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Find_Link_And_Ring_The_Device()
    {
        _mdmProvider.WithDevice(AndroidDevice("d1"));

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.Sent, response.Outcome);
        Assert.AreEqual("FakeMdm", response.Provider);
        Assert.AreEqual("PDT-d1", response.DeviceName);
        Assert.AreEqual("Android", response.OperatingSystem);
        Assert.AreEqual(Now.UtcDateTime, response.RequestedAtUtc);
        CollectionAssert.AreEqual(new[] { "d1" }, _mdmProvider.RungDeviceIds);

        var lookup = _mdmProvider.Lookups.Single();
        Assert.AreEqual("SN-001", lookup.SerialNumber);
        Assert.AreEqual("356938035643809", lookup.Imei);

        var link = _mdmDeviceRepository.Devices.Single();
        Assert.AreEqual(_asset.Id, link.AssetId);
        Assert.AreEqual("FakeMdm", link.Provider);
        Assert.AreEqual("d1", link.DeviceId);
        Assert.AreEqual(MdmRingOutcome.Sent, link.LastRingOutcome);
        Assert.AreEqual(_currentUser.Id, link.LastRingRequestedByUserId);
        Assert.AreEqual(Now.UtcDateTime, link.LastRingRequestedAtUtc);
        Assert.AreEqual(1, _mdmDeviceRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Use_The_Existing_Link_Without_A_New_Lookup()
    {
        var link = AssetMdmDevice.Create(_asset.Id, "FakeMdm");
        link.LinkDevice("d1", "PDT-d1", "Android", Now.UtcDateTime.AddDays(-1));
        _mdmDeviceRepository.Seed(link);
        _mdmProvider.WithDevice(AndroidDevice("d1") with { SerialNumber = "other" });

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.Sent, response.Outcome);
        Assert.IsEmpty(_mdmProvider.Lookups);
        CollectionAssert.AreEqual(new[] { "d1" }, _mdmProvider.RequestedDeviceIds);
        Assert.HasCount(1, _mdmDeviceRepository.Devices);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Look_Up_Again_When_The_Linked_Device_Is_Gone()
    {
        var link = AssetMdmDevice.Create(_asset.Id, "FakeMdm");
        link.LinkDevice("old", null, null, Now.UtcDateTime.AddDays(-1));
        _mdmDeviceRepository.Seed(link);
        _mdmProvider.WithDevice(AndroidDevice("new"));

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.Sent, response.Outcome);
        Assert.AreEqual("new", link.DeviceId);
        CollectionAssert.AreEqual(new[] { "new" }, _mdmProvider.RungDeviceIds);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Return_DeviceNotFound_When_Mdm_Has_No_Device()
    {
        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.DeviceNotFound, response.Outcome);
        Assert.IsNull(response.DeviceName);

        var link = _mdmDeviceRepository.Devices.Single();
        Assert.IsNull(link.DeviceId);
        Assert.AreEqual(MdmRingOutcome.DeviceNotFound, link.LastRingOutcome);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Not_Ring_A_Device_That_Cannot_Be_Rung()
    {
        _mdmProvider.WithDevice(AndroidDevice("d1") with
        {
            OperatingSystem = "Windows",
            RingAvailability = MdmRingAvailability.UnsupportedPlatform
        });

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.NotSupported, response.Outcome);
        StringAssert.Contains(response.Message, "Windows");
        Assert.IsEmpty(_mdmProvider.RungDeviceIds);
        Assert.AreEqual("d1", _mdmDeviceRepository.Devices.Single().DeviceId);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Unlink_When_The_Device_Disappears_While_Ringing()
    {
        _mdmProvider.WithDevice(AndroidDevice("d1"));
        _mdmProvider.RingException = new MdmDeviceNotFoundException("d1");

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.DeviceNotFound, response.Outcome);
        Assert.IsNull(_mdmDeviceRepository.Devices.Single().DeviceId);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Return_Failed_And_Record_It_When_The_Mdm_Fails()
    {
        _mdmProvider.FindException = new MdmProviderException("forbidden", 403);

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.Failed, response.Outcome);
        StringAssert.Contains(response.Message, "jogosultság");
        Assert.AreEqual(MdmRingOutcome.Failed, _mdmDeviceRepository.Devices.Single().LastRingOutcome);
        Assert.AreEqual(1, _mdmDeviceRepository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task HandleAsync_Should_Return_NotConfigured_Without_Calling_The_Mdm()
    {
        _mdmProvider.IsEnabled = false;

        var response = await _handler.HandleAsync(_asset.Id);

        Assert.AreEqual(MdmRingOutcome.NotConfigured, response.Outcome);
        Assert.IsEmpty(_mdmProvider.Lookups);
        Assert.IsEmpty(_mdmDeviceRepository.Devices);
    }

    private static MdmDevice AndroidDevice(string deviceId) =>
        new(deviceId, $"PDT-{deviceId}", "SN-001", "Android", MdmRingAvailability.Available);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
