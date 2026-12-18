using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Tests.Builders;

namespace AssetManagement.Tests.Domain.Inventories;

[TestClass]
public sealed class InventoryTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid OtherStoreId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateTime NowUtc = new(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);
    private int _serial;

    [TestMethod]
    public void Start_Should_Expect_Only_Active_Assets_Of_Selected_Types_At_The_Store()
    {
        var expected = Asset(AssetType.PDT, AssetStatus.In_Store);
        var used = Asset(AssetType.PDT, AssetStatus.Used_In_Store);
        var inService = Asset(AssetType.PDT, AssetStatus.In_Service);
        var disposed = Asset(AssetType.PDT, AssetStatus.Disposed);
        var notebook = Asset(AssetType.Notebook, AssetStatus.In_Store);
        var otherStore = Asset(AssetType.PDT, AssetStatus.In_Store, OtherStoreId);

        var inventory = Start(InventoryType.Store, [AssetType.PDT], [expected, used, inService, disposed, notebook, otherStore]);

        CollectionAssert.AreEquivalent(new[] { expected.Id, used.Id }, inventory.Items.Select(item => item.AssetId).ToArray());
        Assert.IsTrue(inventory.Items.All(item => item.IsExpected && item.Result == InventoryItemResult.Pending));
        Assert.AreEqual(InventoryStatus.InProgress, inventory.Status);
        CollectionAssert.AreEqual(new[] { AssetType.PDT }, inventory.AssetTypes.ToArray());
    }

    [TestMethod]
    public void Start_Should_Use_The_Selected_Categories_For_An_It_Inventory()
    {
        var pdt = Asset(AssetType.PDT, AssetStatus.In_Store);
        var monitor = Asset(AssetType.Monitor, AssetStatus.Used_In_Store);

        var inventory = Start(InventoryType.It, [AssetType.PDT], [pdt, monitor]);

        CollectionAssert.AreEqual(new[] { pdt.Id }, inventory.Items.Select(item => item.AssetId).ToArray());
        CollectionAssert.AreEqual(new[] { AssetType.PDT }, inventory.AssetTypes.ToArray());
    }

    [TestMethod]
    public void Start_Should_Cover_Every_Category_For_An_It_Inventory_Without_A_Selection()
    {
        var pdt = Asset(AssetType.PDT, AssetStatus.In_Store);
        var monitor = Asset(AssetType.Monitor, AssetStatus.Used_In_Store);

        var inventory = Start(InventoryType.It, [], [pdt, monitor]);

        Assert.AreEqual(2, inventory.Items.Count);
        CollectionAssert.AreEquivalent(Inventory.CountableAssetTypes.ToArray(), inventory.AssetTypes.ToArray());
        CollectionAssert.DoesNotContain(inventory.AssetTypes.ToArray(), AssetType.Unknown);
    }

    [TestMethod]
    public void Start_Should_Require_A_Category_For_A_Store_Inventory()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Start(InventoryType.Store, [], []));
        Assert.ThrowsExactly<ArgumentException>(() => Start(InventoryType.Store, [AssetType.Unknown], []));
    }

    [TestMethod]
    public void Start_Should_Reject_A_Past_Due_Date()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Inventory.Start(
            "LT-1", InventoryType.It, StoreId, [], Today.AddDays(-1), Today, null, [], UserId, "Teszt", NowUtc));
    }

    [TestMethod]
    public void RegisterScan_Should_Mark_Expected_And_Record_Unexpected_Assets()
    {
        var expected = Asset(AssetType.PDT, AssetStatus.In_Store);
        var foreign = Asset(AssetType.PDT, AssetStatus.In_Store, OtherStoreId);
        var inventory = Start(InventoryType.Store, [AssetType.PDT], [expected]);

        Assert.AreEqual(InventoryScanOutcome.Found, inventory.RegisterScan(expected, UserId, "Teszt", NowUtc).Outcome);
        Assert.AreEqual(InventoryScanOutcome.AlreadyFound, inventory.RegisterScan(expected, UserId, "Teszt", NowUtc).Outcome);

        var (item, outcome) = inventory.RegisterScan(foreign, UserId, "Teszt", NowUtc);
        Assert.AreEqual(InventoryScanOutcome.Unexpected, outcome);
        Assert.IsFalse(item.IsExpected);
        Assert.AreEqual(InventoryItemResult.Unexpected, item.Result);
        Assert.AreEqual(OtherStoreId, item.AssignedStoreIdAtStart);

        Assert.AreEqual(InventoryScanOutcome.AlreadyUnexpected, inventory.RegisterScan(foreign, UserId, "Teszt", NowUtc).Outcome);
        Assert.AreEqual(2, inventory.Items.Count);
    }

    [TestMethod]
    public void MarkItem_Should_Set_And_Clear_The_Result()
    {
        var asset = Asset(AssetType.PDT, AssetStatus.In_Store);
        var inventory = Start(InventoryType.Store, [AssetType.PDT], [asset]);
        var itemId = inventory.Items.Single().Id;

        var item = inventory.MarkItem(itemId, InventoryItemResult.Missing, " sérült ", UserId, "Teszt", NowUtc);
        Assert.AreEqual(InventoryItemResult.Missing, item.Result);
        Assert.AreEqual("sérült", item.Note);
        Assert.AreEqual(UserId, item.CheckedByUserId);

        inventory.MarkItem(itemId, InventoryItemResult.Pending, null, UserId, "Teszt", NowUtc);
        Assert.AreEqual(InventoryItemResult.Pending, item.Result);
        Assert.IsNull(item.CheckedByUserId);
    }

    [TestMethod]
    public void MarkItem_Should_Reject_Unexpected_Items_And_Unknown_Items()
    {
        var foreign = Asset(AssetType.PDT, AssetStatus.In_Store, OtherStoreId);
        var inventory = Start(InventoryType.Store, [AssetType.PDT], []);
        var (unexpected, _) = inventory.RegisterScan(foreign, UserId, "Teszt", NowUtc);

        Assert.ThrowsExactly<InventoryStateConflictException>(
            () => inventory.MarkItem(unexpected.Id, InventoryItemResult.Found, null, UserId, "Teszt", NowUtc));
        Assert.ThrowsExactly<InventoryItemNotFoundException>(
            () => inventory.MarkItem(Guid.NewGuid(), InventoryItemResult.Found, null, UserId, "Teszt", NowUtc));
    }

    [TestMethod]
    public void Submit_Should_Turn_Pending_Items_Into_Missing_And_Reopen_Should_Undo_Only_That()
    {
        var found = Asset(AssetType.PDT, AssetStatus.In_Store);
        var markedMissing = Asset(AssetType.PDT, AssetStatus.In_Store);
        var pending = Asset(AssetType.PDT, AssetStatus.In_Store);
        var inventory = Start(InventoryType.Store, [AssetType.PDT], [found, markedMissing, pending]);

        inventory.RegisterScan(found, UserId, "Teszt", NowUtc);
        inventory.MarkItem(ItemOf(inventory, markedMissing).Id, InventoryItemResult.Missing, null, UserId, "Teszt", NowUtc);

        inventory.Submit(UserId, "Teszt", NowUtc);

        Assert.AreEqual(InventoryStatus.Submitted, inventory.Status);
        Assert.AreEqual(InventoryItemResult.Missing, ItemOf(inventory, pending).Result);
        Assert.IsTrue(ItemOf(inventory, pending).IsMissingBySubmission);
        Assert.IsFalse(ItemOf(inventory, markedMissing).IsMissingBySubmission);
        Assert.ThrowsExactly<InventoryStateConflictException>(() => inventory.RegisterScan(pending, UserId, "Teszt", NowUtc));

        inventory.Reopen();

        Assert.AreEqual(InventoryStatus.InProgress, inventory.Status);
        Assert.AreEqual(InventoryItemResult.Pending, ItemOf(inventory, pending).Result);
        Assert.AreEqual(InventoryItemResult.Missing, ItemOf(inventory, markedMissing).Result);
        Assert.AreEqual(InventoryItemResult.Found, ItemOf(inventory, found).Result);
        Assert.IsNull(inventory.SubmittedAtUtc);
    }

    [TestMethod]
    public void Approve_Should_Require_A_Submitted_Inventory_And_Close_It()
    {
        var inventory = Start(InventoryType.It, [], []);
        var stamp = inventory.ConcurrencyStamp;

        Assert.ThrowsExactly<InventoryStateConflictException>(() => inventory.Approve(UserId, "IT", NowUtc));

        inventory.Submit(UserId, "IT", NowUtc);
        inventory.Approve(UserId, "IT", NowUtc);

        Assert.AreEqual(InventoryStatus.Approved, inventory.Status);
        Assert.AreEqual("IT", inventory.ClosedByUserName);
        Assert.IsFalse(inventory.IsOpen);
        Assert.AreNotEqual(stamp, inventory.ConcurrencyStamp);
        Assert.ThrowsExactly<InventoryStateConflictException>(() => inventory.Cancel(UserId, "IT", NowUtc));
    }

    [TestMethod]
    public void Cancel_Should_Close_An_Open_Inventory()
    {
        var inventory = Start(InventoryType.It, [], []);

        inventory.Cancel(UserId, "IT", NowUtc);

        Assert.AreEqual(InventoryStatus.Cancelled, inventory.Status);
        Assert.ThrowsExactly<InventoryStateConflictException>(() => inventory.Submit(UserId, "IT", NowUtc));
    }

    [TestMethod]
    public void RemoveUnexpectedItem_Should_Remove_Only_Unexpected_Items()
    {
        var expected = Asset(AssetType.PDT, AssetStatus.In_Store);
        var foreign = Asset(AssetType.PDT, AssetStatus.In_Store, OtherStoreId);
        var inventory = Start(InventoryType.Store, [AssetType.PDT], [expected]);
        var (unexpected, _) = inventory.RegisterScan(foreign, UserId, "Teszt", NowUtc);

        Assert.ThrowsExactly<InventoryStateConflictException>(() => inventory.RemoveUnexpectedItem(ItemOf(inventory, expected).Id));

        inventory.RemoveUnexpectedItem(unexpected.Id);

        Assert.AreEqual(1, inventory.Items.Count);
    }

    private static InventoryItem ItemOf(Inventory inventory, Asset asset) =>
        inventory.Items.Single(item => item.AssetId == asset.Id);

    private static Inventory Start(InventoryType type, AssetType[] assetTypes, Asset[] assets) =>
        Inventory.Start("LT-2026-000001", type, StoreId, assetTypes, Today.AddDays(10), Today, null, assets, UserId, "Teszt Elek", NowUtc);

    private Asset Asset(AssetType type, AssetStatus status, Guid? storeId = null)
    {
        _serial++;

        return new AssetBuilder()
            .WithAssetType(type)
            .WithAssetStatus(status)
            .WithAssignedStoreId(storeId ?? StoreId)
            .WithSerialNumber($"SN-{_serial}")
            .WithInventoryNumber(_serial)
            .WithAssignedEmployeeNumber(null)
            .Build();
    }
}
