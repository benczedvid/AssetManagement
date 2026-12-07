using System.Text.Json;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Runtime;

namespace AssetManagement.Tests.Application.Settings;

[TestClass]
public sealed class SettingValueParserTests
{
    private static SettingFieldDefinition Field(SettingValueType type) =>
        new("Section", "Property", "Label", type, "Group");

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    [TestMethod]
    public void Schedule_Should_Be_Stored_As_Cron()
    {
        var parsed = SettingValueParser.TryParse(Field(SettingValueType.Schedule), Json("""{"time":"07:05","days":["SUN","MON"]}"""), null, out var stored, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual("0 5 7 ? * MON,SUN", stored);
    }

    [TestMethod]
    public void Schedule_Without_Days_Should_Be_Rejected()
    {
        var parsed = SettingValueParser.TryParse(Field(SettingValueType.Schedule), Json("""{"time":"07:05","days":[]}"""), null, out _, out var error);

        Assert.IsFalse(parsed);
        Assert.IsNotNull(error);
    }

    [TestMethod]
    public void Custom_Schedule_Can_Only_Be_Kept_Not_Set()
    {
        const string current = "0 0/5 * ? * *";

        Assert.IsTrue(SettingValueParser.TryParse(Field(SettingValueType.Schedule), Json($$"""{"customCron":"{{current}}"}"""), current, out var kept, out _));
        Assert.AreEqual(current, kept);

        Assert.IsFalse(SettingValueParser.TryParse(Field(SettingValueType.Schedule), Json("""{"customCron":"* * * ? * *"}"""), current, out _, out _));
    }

    [TestMethod]
    public void Email_List_Should_Accept_Store_Placeholders_And_Remove_Duplicates()
    {
        var parsed = SettingValueParser.TryParse(
            Field(SettingValueType.EmailAddressList),
            Json("""[" prak_{0}_sm@praktiker.hu ","PRAK_{0}_SM@praktiker.hu","",  "it@praktiker.hu"]"""),
            null,
            out var stored,
            out _);

        Assert.IsTrue(parsed);
        CollectionAssert.AreEqual(new[] { "prak_{0}_sm@praktiker.hu", "it@praktiker.hu" }, SettingValueConverter.DeserializeList(stored));
    }

    [TestMethod]
    public void Email_List_Should_Reject_Invalid_Addresses()
    {
        Assert.IsFalse(SettingValueParser.TryParse(Field(SettingValueType.EmailAddressList), Json("""["nem-email"]"""), null, out _, out var error));
        StringAssert.Contains(error, "nem-email");
    }

    [TestMethod]
    [DataRow("15", true, "00:15:00")]
    [DataRow("0", false, null)]
    [DataRow("\"15\"", false, null)]
    public void Interval_Should_Be_Stored_As_TimeSpan(string json, bool expectedResult, string? expectedValue)
    {
        var parsed = SettingValueParser.TryParse(Field(SettingValueType.IntervalMinutes), Json(json), null, out var stored, out _);

        Assert.AreEqual(expectedResult, parsed);
        Assert.AreEqual(expectedValue, stored);
    }

    [TestMethod]
    public void Empty_Text_Should_Be_Stored_As_Null()
    {
        Assert.IsTrue(SettingValueParser.TryParse(Field(SettingValueType.EmailAddress), Json("\"  \""), "x@y.hu", out var stored, out _));
        Assert.IsNull(stored);
    }

    [TestMethod]
    public void Url_Must_Be_Absolute_Http()
    {
        Assert.IsTrue(SettingValueParser.TryParse(Field(SettingValueType.Url), Json("\"https://eszkoz.praktiker.hu\""), null, out _, out _));
        Assert.IsFalse(SettingValueParser.TryParse(Field(SettingValueType.Url), Json("\"ftp://x\""), null, out _, out _));
    }
}
