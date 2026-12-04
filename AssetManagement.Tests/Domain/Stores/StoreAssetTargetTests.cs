using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Tests.Domain.Stores;

[TestClass]
public sealed class StoreAssetTargetTests
{
    [TestMethod]
    public void Create_Should_Set_Properties()
    {
        var storeId = Guid.NewGuid();

        var target = StoreAssetTarget.Create(storeId, AssetType.PDT, 45);

        Assert.AreNotEqual(Guid.Empty, target.Id);
        Assert.AreEqual(storeId, target.StoreId);
        Assert.AreEqual(AssetType.PDT, target.AssetType);
        Assert.AreEqual(45, target.TargetCount);
    }

    [TestMethod]
    public void Create_Should_Allow_Zero_Target()
    {
        var target = StoreAssetTarget.Create(Guid.NewGuid(), AssetType.Printer, 0);

        Assert.AreEqual(0, target.TargetCount);
    }

    [TestMethod]
    public void Create_Should_Throw_When_Store_Id_Is_Empty()
    {
        Assert.ThrowsExactly<ArgumentException>(() => StoreAssetTarget.Create(Guid.Empty, AssetType.PDT, 1));
    }

    [TestMethod]
    public void Create_Should_Throw_When_Asset_Type_Is_Unknown()
    {
        Assert.ThrowsExactly<ArgumentException>(() => StoreAssetTarget.Create(Guid.NewGuid(), AssetType.Unknown, 1));
    }

    [TestMethod]
    public void Create_Should_Throw_When_Asset_Type_Is_Undefined()
    {
        Assert.ThrowsExactly<ArgumentException>(() => StoreAssetTarget.Create(Guid.NewGuid(), (AssetType)999, 1));
    }

    [TestMethod]
    public void Create_Should_Throw_When_Target_Is_Negative()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StoreAssetTarget.Create(Guid.NewGuid(), AssetType.PDT, -1));
    }

    [TestMethod]
    public void UpdateTargetCount_Should_Change_Target()
    {
        var target = StoreAssetTarget.Create(Guid.NewGuid(), AssetType.PDT, 1);

        target.UpdateTargetCount(7);

        Assert.AreEqual(7, target.TargetCount);
    }

    [TestMethod]
    public void UpdateTargetCount_Should_Throw_When_Target_Is_Negative()
    {
        var target = StoreAssetTarget.Create(Guid.NewGuid(), AssetType.PDT, 1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => target.UpdateTargetCount(-5));
        Assert.AreEqual(1, target.TargetCount);
    }
}
