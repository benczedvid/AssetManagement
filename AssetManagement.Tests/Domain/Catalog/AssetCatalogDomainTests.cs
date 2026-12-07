using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;
using AssetManagement.Tests.Builders;

namespace AssetManagement.Tests.Domain.Catalog;

[TestClass]
public sealed class AssetCatalogDomainTests
{
    [TestMethod]
    public void Manufacturer_Create_Should_Normalize_Name_And_Be_Active()
    {
        var manufacturer = Manufacturer.Create("  Hewlett   Packard ");

        Assert.AreEqual("Hewlett Packard", manufacturer.Name);
        Assert.IsTrue(manufacturer.IsActive);
        Assert.AreNotEqual(Guid.Empty, manufacturer.Id);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Manufacturer_Create_Should_Reject_Empty_Name(string name)
    {
        Assert.ThrowsExactly<ArgumentException>(() => Manufacturer.Create(name));
    }

    [TestMethod]
    public void Manufacturer_Create_Should_Reject_Too_Long_Name()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Manufacturer.Create(new string('x', Manufacturer.NameMaxLength + 1)));
    }

    [TestMethod]
    public void Manufacturer_Archive_And_Restore_Should_Toggle_IsActive()
    {
        var manufacturer = Manufacturer.Create("HP");

        manufacturer.Archive();
        Assert.IsFalse(manufacturer.IsActive);

        manufacturer.Restore();
        Assert.IsTrue(manufacturer.IsActive);
    }

    [TestMethod]
    public void AssetModel_Create_Should_Link_Manufacturer_And_Category()
    {
        var manufacturer = Manufacturer.Create("HP");

        var model = AssetModel.Create(manufacturer, AssetType.Notebook, " EliteBook 840 G10 ");

        Assert.AreEqual(manufacturer.Id, model.ManufacturerId);
        Assert.AreEqual(AssetType.Notebook, model.AssetType);
        Assert.AreEqual("EliteBook 840 G10", model.Name);
        Assert.IsTrue(model.IsSelectable);
    }

    [TestMethod]
    public void AssetModel_Create_Should_Reject_Unknown_Category()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => AssetModel.Create(Manufacturer.Create("HP"), AssetType.Unknown, "X"));
    }

    [TestMethod]
    public void AssetModel_Should_Not_Be_Selectable_When_It_Or_Its_Manufacturer_Is_Archived()
    {
        var manufacturer = Manufacturer.Create("HP");
        var model = AssetModel.Create(manufacturer, AssetType.Monitor, "E24 G5");

        model.Archive();
        Assert.IsFalse(model.IsSelectable);

        model.Restore();
        manufacturer.Archive();
        Assert.IsFalse(model.IsSelectable);
    }

    [TestMethod]
    public void Asset_ApplyModel_Should_Copy_Names_And_Set_Model()
    {
        var model = AssetModel.Create(Manufacturer.Create("Lenovo"), AssetType.Notebook, "ThinkPad T14");
        var asset = new AssetBuilder().WithAssetType(AssetType.Notebook).Build();

        asset.ApplyModel(model);

        Assert.AreEqual(model.Id, asset.AssetModelId);
        Assert.AreEqual("Lenovo", asset.Manufacturer);
        Assert.AreEqual("ThinkPad T14", asset.Model);
    }

    [TestMethod]
    public void Asset_ApplyModel_Should_Reject_Model_Of_Another_Category()
    {
        var model = AssetModel.Create(Manufacturer.Create("Dell"), AssetType.Monitor, "P2422H");
        var asset = new AssetBuilder().WithAssetType(AssetType.Notebook).Build();

        Assert.ThrowsExactly<ArgumentException>(() => asset.ApplyModel(model));
        Assert.IsNull(asset.AssetModelId);
    }
}
