using AssetManagement.Domain.Entities.DeviceTelemetry;

namespace AssetManagement.Tests.Domain.DeviceTelemetry;

[TestClass]
public sealed class AssetBatteryReadingTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Create_Should_Throw_When_AssetId_Is_Empty()
    {
        Assert.ThrowsExactly<ArgumentException>(() => AssetBatteryReading.Create(Guid.Empty, Now, Now, new AssetBatteryReadingValues()));
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(101)]
    public void Create_Should_Reject_Level_Out_Of_Range(int level)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues { LevelPercent = level }));
    }

    [TestMethod]
    public void Create_Should_Reject_Undefined_Enum_Value()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues { Health = (BatteryHealth)42 }));
    }

    [TestMethod]
    public void Create_Should_Require_The_Source_Of_A_Reported_Cycle_Count()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues { CycleCount = 10 }));
    }

    [TestMethod]
    public void Create_Should_Keep_A_Reported_Cycle_Count()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues
        {
            CycleCount = 312,
            CycleCountSource = BatteryCycleCountSource.Vendor,
            RatedCapacityMah = 4000,
            TotalCumulativeChargeMah = 100_000
        });

        Assert.AreEqual(312, reading.CycleCount);
        Assert.AreEqual(BatteryCycleCountSource.Vendor, reading.CycleCountSource);
    }

    [TestMethod]
    public void Create_Should_Estimate_The_Cycle_Count_From_The_Cumulative_Charge()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues
        {
            RatedCapacityMah = 4150,
            TotalCumulativeChargeMah = 500_000
        });

        Assert.AreEqual(120, reading.CycleCount);
        Assert.AreEqual(BatteryCycleCountSource.Estimated, reading.CycleCountSource);
    }

    [TestMethod]
    public void Create_Should_Leave_The_Cycle_Count_Empty_Without_Data()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues { LevelPercent = 50 });

        Assert.IsNull(reading.CycleCount);
        Assert.IsNull(reading.CycleCountSource);
    }

    [TestMethod]
    public void Create_Should_Clamp_A_Future_Device_Time_To_The_Receive_Time()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), Now.AddHours(2), Now, new AssetBatteryReadingValues());

        Assert.AreEqual(Now, reading.RecordedAtUtc);
    }

    [TestMethod]
    public void Create_Should_Use_The_Receive_Time_When_The_Device_Time_Is_Missing()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), null, Now, new AssetBatteryReadingValues());

        Assert.AreEqual(Now, reading.RecordedAtUtc);
    }

    [TestMethod]
    public void Create_Should_Trim_And_Truncate_Texts()
    {
        var reading = AssetBatteryReading.Create(Guid.NewGuid(), Now, Now, new AssetBatteryReadingValues
        {
            BatterySerialNumber = "  T1234  ",
            DeviceModel = new string('m', AssetBatteryReading.MaximumTextLength + 10),
            BatteryPartNumber = " "
        });

        Assert.AreEqual("T1234", reading.BatterySerialNumber);
        Assert.AreEqual(AssetBatteryReading.MaximumTextLength, reading.DeviceModel!.Length);
        Assert.IsNull(reading.BatteryPartNumber);
    }
}
