using AssetManagement.Application.Settings.Runtime;

namespace AssetManagement.Tests.Application.Settings;

[TestClass]
public sealed class SimpleScheduleTests
{
    [TestMethod]
    [DataRow("0 0 7 ? * *", "07:00", 7, "Naponta 07:00")]
    [DataRow("0 05 20 ? * *", "20:05", 7, "Naponta 20:05")]
    [DataRow("0 00 12 ? * *", "12:00", 7, "Naponta 12:00")]
    [DataRow("0 0 7 ? * MON", "07:00", 1, "Hétfőnként 07:00")]
    [DataRow("0 30 6 ? * MON,TUE,WED,THU,FRI", "06:30", 5, "Hétköznap 06:30")]
    [DataRow("0 15 8 ? * FRI,MON", "08:15", 2, "Hétfő, péntek 08:15")]
    public void TryParseCron_Should_Read_The_Current_Production_Schedules(string cron, string time, int dayCount, string description)
    {
        var schedule = SimpleSchedule.TryParseCron(cron);

        Assert.IsNotNull(schedule);
        Assert.AreEqual(time, schedule.Time.ToString("HH:mm"));
        Assert.AreEqual(dayCount, schedule.Days.Count);
        Assert.AreEqual(description, schedule.Describe());
    }

    [TestMethod]
    [DataRow("0 0/5 * ? * *")]
    [DataRow("0 0 7 1 * ?")]
    [DataRow("0 0 25 ? * *")]
    [DataRow("")]
    [DataRow(null)]
    public void TryParseCron_Should_Return_Null_For_Custom_Schedules(string? cron)
    {
        Assert.IsNull(SimpleSchedule.TryParseCron(cron));
    }

    [TestMethod]
    public void ToCronExpression_Should_Round_Trip()
    {
        var daily = SimpleSchedule.Create(new TimeOnly(7, 0), Enum.GetValues<DayOfWeek>());
        var weekly = SimpleSchedule.Create(new TimeOnly(6, 30), [DayOfWeek.Friday, DayOfWeek.Monday]);

        Assert.AreEqual("0 0 7 ? * *", daily.ToCronExpression());
        Assert.AreEqual("0 30 6 ? * MON,FRI", weekly.ToCronExpression());
        Assert.AreEqual(weekly, SimpleSchedule.TryParseCron(weekly.ToCronExpression()) with { Days = weekly.Days });
    }

    [TestMethod]
    public void DescribeCron_Should_Show_Custom_Schedules_As_They_Are()
    {
        Assert.AreEqual("Egyedi ütemezés (0 0/5 * ? * *)", SimpleSchedule.DescribeCron("0 0/5 * ? * *"));
    }
}
