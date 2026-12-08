using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Tests.Domain.Mdm;

[TestClass]
public sealed class AssetMdmDeviceTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 8, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Create_Should_Throw_When_AssetId_Is_Empty()
    {
        Assert.ThrowsExactly<ArgumentException>(() => AssetMdmDevice.Create(Guid.Empty, "Intune"));
    }

    [TestMethod]
    public void Create_Should_Throw_When_Provider_Is_Empty()
    {
        Assert.ThrowsExactly<ArgumentException>(() => AssetMdmDevice.Create(Guid.NewGuid(), " "));
    }

    [TestMethod]
    public void LinkDevice_Should_Keep_LinkedAt_When_The_Same_Device_Is_Refreshed()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");

        device.LinkDevice("d1", "PDT-01", "Android", Now);
        device.LinkDevice("d1", "PDT-01 új", "Android", Now.AddHours(1));

        Assert.AreEqual("d1", device.DeviceId);
        Assert.AreEqual("PDT-01 új", device.DeviceName);
        Assert.AreEqual(Now, device.LinkedAtUtc);
    }

    [TestMethod]
    public void LinkDevice_Should_Reset_LinkedAt_When_The_Device_Changes()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");

        device.LinkDevice("d1", null, null, Now);
        device.LinkDevice("d2", null, null, Now.AddHours(1));

        Assert.AreEqual("d2", device.DeviceId);
        Assert.AreEqual(Now.AddHours(1), device.LinkedAtUtc);
    }

    [TestMethod]
    public void LinkDevice_Should_Throw_When_DeviceId_Is_Too_Long()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");

        Assert.ThrowsExactly<ArgumentException>(() =>
            device.LinkDevice(new string('x', AssetMdmDevice.MaximumDeviceIdLength + 1), null, null, Now));
    }

    [TestMethod]
    public void UnlinkDevice_Should_Clear_The_Device_Data()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");
        device.LinkDevice("d1", "PDT-01", "Android", Now);

        device.UnlinkDevice();

        Assert.IsNull(device.DeviceId);
        Assert.IsNull(device.DeviceName);
        Assert.IsNull(device.OperatingSystem);
        Assert.IsNull(device.LinkedAtUtc);
    }

    [TestMethod]
    public void RecordRing_Should_Store_The_Last_Request_And_Truncate_The_Message()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");
        var userId = Guid.NewGuid();

        device.RecordRing(MdmRingOutcome.Failed, new string('m', 1500), userId, "Teszt Elek", Now);

        Assert.AreEqual(MdmRingOutcome.Failed, device.LastRingOutcome);
        Assert.AreEqual(AssetMdmDevice.MaximumMessageLength, device.LastRingMessage!.Length);
        Assert.AreEqual(userId, device.LastRingRequestedByUserId);
        Assert.AreEqual("Teszt Elek", device.LastRingRequestedByUserName);
        Assert.AreEqual(Now, device.LastRingRequestedAtUtc);
    }

    [TestMethod]
    public void RecordRing_Should_Throw_When_Outcome_Is_Invalid()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            device.RecordRing((MdmRingOutcome)99, null, Guid.NewGuid(), "Teszt Elek", Now));
    }

    [TestMethod]
    public void RecordRing_Should_Throw_When_User_Is_Empty()
    {
        var device = AssetMdmDevice.Create(Guid.NewGuid(), "Intune");

        Assert.ThrowsExactly<ArgumentException>(() =>
            device.RecordRing(MdmRingOutcome.Sent, null, Guid.Empty, "Teszt Elek", Now));
    }
}

[TestClass]
public sealed class AssetUpdateOperatingSystemTests
{
    [TestMethod]
    public void UpdateOperatingSystem_Should_Set_Trimmed_Values_And_Report_The_Change()
    {
        var asset = new AssetManagement.Tests.Builders.AssetBuilder().WithOperatingSystem("Android").WithOperatingSystemVersion("12").Build();

        var changed = asset.UpdateOperatingSystem(" Android ", " 14 ");

        Assert.IsTrue(changed);
        Assert.AreEqual("Android", asset.OperatingSystem);
        Assert.AreEqual("14", asset.OperatingSystemVersion);
    }

    [TestMethod]
    public void UpdateOperatingSystem_Should_Ignore_Empty_Values()
    {
        var asset = new AssetManagement.Tests.Builders.AssetBuilder().WithOperatingSystem("Android").WithOperatingSystemVersion("12").Build();

        var changed = asset.UpdateOperatingSystem(null, " ");

        Assert.IsFalse(changed);
        Assert.AreEqual("Android", asset.OperatingSystem);
        Assert.AreEqual("12", asset.OperatingSystemVersion);
    }
}
