using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Settings.Definitions;

namespace AssetManagement.Tests.Application.Settings;

[TestClass]
public sealed class ApplicationSettingDefinitionsTests
{
    [TestMethod]
    public void FindField_Should_Find_A_Field_Of_A_Section_Whose_Name_Contains_A_Colon()
    {
        var field = ApplicationSettingDefinitions.FindField("Mdm:Synchronization:Interval");

        Assert.IsNotNull(field);
        Assert.AreEqual(SynchronizeMdmDevicesOptions.SectionName, field.SectionName);
        Assert.AreEqual(SettingValueType.IntervalMinutes, field.Type);
    }

    [TestMethod]
    public void FindField_Should_Still_Find_Fields_Of_Simple_Sections()
    {
        Assert.IsNotNull(ApplicationSettingDefinitions.FindField("OverdueAssetReport:Subject"));
    }

    [TestMethod]
    [DataRow("Mdm:Intune:GraphBaseUrl")]
    [DataRow("Mdm:Provider")]
    [DataRow("Mdm:Synchronization")]
    [DataRow("MicrosoftGraphEmail:ClientSecret")]
    [DataRow("Subject")]
    public void FindField_Should_Not_Expose_Settings_Outside_The_Allow_List(string key)
    {
        Assert.IsNull(ApplicationSettingDefinitions.FindField(key));
    }

    [TestMethod]
    public void The_Mdm_Synchronization_Section_Should_Be_Editable()
    {
        var section = ApplicationSettingDefinitions.FindSection(SynchronizeMdmDevicesOptions.SectionName);

        Assert.IsNotNull(section);
        Assert.AreEqual(SettingSectionKind.MdmSynchronization, section.Kind);
        Assert.IsFalse(section.HasScheduledJob);
        CollectionAssert.AreEquivalent(
            new[] { "Mdm:Synchronization:Enabled", "Mdm:Synchronization:Interval" },
            section.Fields.Select(field => field.Key).ToArray());
    }
}
