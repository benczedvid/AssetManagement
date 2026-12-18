using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Inventories.Exceptions;
using AssetManagement.Application.Stores;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Tests.Application.Inventories;

[TestClass]
public sealed class InventoryHandlerTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 20);

    private InventoryTestDatabase _database = null!;
    private Store _store = null!;
    private Store _otherStore = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _database = await InventoryTestDatabase.CreateAsync();
        _store = await _database.AddStoreAsync("101", "Budaörs");
        _otherStore = await _database.AddStoreAsync("205", "Debrecen");
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _database.DisposeAsync();
    }

    [TestMethod]
    public async Task Start_Should_Take_The_Snapshot_And_Notify()
    {
        _database.UseItUser();
        var active = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Service);
        await _database.AddAssetAsync(_store.Id, AssetType.Notebook, AssetStatus.In_Store);

        var response = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(_store.Id, InventoryType.Store, [AssetType.PDT], DueDate, "év végi"));

        Assert.AreEqual("LT-2026-000001", response.Code);
        Assert.AreEqual(InventoryStatus.InProgress, response.Status);
        Assert.AreEqual("101", response.StoreNumber);
        Assert.AreEqual(active.Id, response.Items.Single().AssetId);
        Assert.AreEqual(1, response.Counts.ExpectedCount);
        Assert.AreEqual("IT Elek", response.CreatedByUserName);
        Assert.IsTrue(response.CanCount);
        Assert.IsTrue(response.CanManage);
        Assert.AreEqual("started", _database.Notifications.Sent.Single().Kind);
    }

    [TestMethod]
    public async Task Start_Should_Reject_A_Second_Open_Inventory_Of_The_Store()
    {
        _database.UseItUser();
        await StartAsync(InventoryType.It);

        await Assert.ThrowsExactlyAsync<InventoryStateConflictException>(() => StartAsync(InventoryType.Store));

        var other = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(_otherStore.Id, InventoryType.It, null, DueDate, null));
        Assert.AreEqual(InventoryStatus.InProgress, other.Status);
    }

    [TestMethod]
    public async Task Start_Should_Allow_A_New_Inventory_After_The_Previous_One_Closed()
    {
        _database.UseItUser();
        var first = await StartAsync(InventoryType.It);
        await _database.ReviewHandler().CancelAsync(first.Id);

        var second = await StartAsync(InventoryType.It);

        Assert.AreNotEqual(first.Id, second.Id);
    }

    [TestMethod]
    public async Task Start_Should_Reject_Store_Users_Past_Due_Dates_And_Unknown_Stores()
    {
        _database.UseStoreUser(_store.Id);
        await Assert.ThrowsExactlyAsync<InventoryAccessDeniedException>(() => StartAsync(InventoryType.Store));

        _database.UseItUser();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(_store.Id, InventoryType.It, null, new DateOnly(2026, 12, 3), null)));
        await Assert.ThrowsExactlyAsync<StoreNotFoundException>(() => _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(Guid.NewGuid(), InventoryType.It, null, DueDate, null)));
    }

    [TestMethod]
    public async Task Preview_Should_Count_Per_Category_And_Show_The_Open_Inventory()
    {
        _database.UseItUser();
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.Used_In_Store);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.Route_To_HQ);

        var before = await _database.PreviewHandler().HandleAsync(_store.Id);
        var pdt = before.Rows.Single(row => row.AssetType == AssetType.PDT);

        Assert.AreEqual(6, before.Rows.Count);
        Assert.AreEqual(2, pdt.ExpectedCount);
        Assert.AreEqual(1, pdt.OtherCount);
        Assert.IsNull(before.OpenInventory);

        var started = await StartAsync(InventoryType.It);
        var after = await _database.PreviewHandler().HandleAsync(_store.Id);

        Assert.AreEqual(started.Id, after.OpenInventory!.Id);
        Assert.AreEqual(2, after.OpenInventory.Counts.ExpectedCount);
    }

    [TestMethod]
    public async Task Scan_Should_Find_By_Inventory_Number_Serial_Number_And_Rfid_Tag()
    {
        _database.UseItUser();
        var byNumber = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var bySerial = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var byRfid = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store, rfidTagId: "E2000017221101441890");
        var inventory = await StartAsync(InventoryType.It);
        var handler = _database.CountHandler();

        var first = await handler.ScanAsync(inventory.Id, new ScanInventoryItemRequest($" {byNumber.InventoryNumber} "));
        var second = await handler.ScanAsync(inventory.Id, new ScanInventoryItemRequest(bySerial.SerialNumber));
        var third = await handler.ScanAsync(inventory.Id, new ScanInventoryItemRequest("E2000017221101441890"));
        var again = await handler.ScanAsync(inventory.Id, new ScanInventoryItemRequest(bySerial.SerialNumber));

        Assert.AreEqual(byNumber.Id, first.Item.AssetId);
        Assert.AreEqual(InventoryScanOutcome.Found, first.Outcome);
        Assert.AreEqual(bySerial.Id, second.Item.AssetId);
        Assert.AreEqual(byRfid.Id, third.Item.AssetId);
        Assert.AreEqual(InventoryScanOutcome.AlreadyFound, again.Outcome);
        Assert.AreEqual(3, again.Counts.FoundCount);
        Assert.AreEqual("IT Elek", third.Item.CheckedByUserName);
    }

    [TestMethod]
    public async Task Scan_Should_Record_An_Asset_Of_Another_Store_As_Unexpected()
    {
        _database.UseItUser();
        var foreign = await _database.AddAssetAsync(_otherStore.Id, AssetType.Notebook, AssetStatus.In_Store);
        var inventory = await StartAsync(InventoryType.It);

        var result = await _database.CountHandler().ScanAsync(inventory.Id, new ScanInventoryItemRequest(foreign.SerialNumber));

        Assert.AreEqual(InventoryScanOutcome.Unexpected, result.Outcome);
        Assert.AreEqual("205", result.Item.ResponsibleStoreNumber);
        Assert.AreEqual(1, result.Counts.UnexpectedCount);

        var details = await _database.DetailsHandler().HandleAsync(inventory.Id);
        Assert.AreEqual(InventoryItemResult.Unexpected, details.Items.Single().Result);

        var reloaded = await _database.AssetRepository.GetByIdAsync(foreign.Id);
        Assert.AreEqual(_otherStore.Id, reloaded!.AssignedStoreId, "The inventory must not change the asset.");
    }

    [TestMethod]
    public async Task Details_Should_List_Inactive_Store_Assets_That_Cannot_Be_Scanned()
    {
        _database.UseItUser();
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var inService = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Service);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.Route_To_HQ);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.Disposed);
        await _database.AddAssetAsync(_store.Id, AssetType.Monitor, AssetStatus.In_Service);
        await _database.AddAssetAsync(_otherStore.Id, AssetType.PDT, AssetStatus.In_Service);
        var inventory = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(_store.Id, InventoryType.Store, [AssetType.PDT], DueDate, null));

        var details = await _database.DetailsHandler().HandleAsync(inventory.Id);

        Assert.AreEqual(1, details.Items.Count);
        CollectionAssert.AreEquivalent(
            new[] { AssetStatus.In_Service, AssetStatus.Route_To_HQ },
            details.InactiveAssets.Select(asset => asset.AssetStatus).ToArray());

        await Assert.ThrowsExactlyAsync<InventoryStateConflictException>(
            () => _database.CountHandler().ScanAsync(inventory.Id, new ScanInventoryItemRequest(inService.SerialNumber)));

        var afterScan = await _database.DetailsHandler().HandleAsync(inventory.Id);
        Assert.AreEqual(1, afterScan.Items.Count, "An inactive asset must not be added to the sheet.");
    }

    [TestMethod]
    public async Task Details_Should_Not_List_Inactive_Assets_Of_A_Closed_Inventory()
    {
        _database.UseItUser();
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Service);
        var inventory = await StartAsync(InventoryType.It);

        var cancelled = await _database.ReviewHandler().CancelAsync(inventory.Id);

        Assert.AreEqual(0, cancelled.InactiveAssets.Count);
    }

    [TestMethod]
    public async Task Scan_Should_Report_An_Unknown_Code()
    {
        _database.UseItUser();
        var inventory = await StartAsync(InventoryType.It);

        await Assert.ThrowsExactlyAsync<InventoryAssetNotFoundException>(
            () => _database.CountHandler().ScanAsync(inventory.Id, new ScanInventoryItemRequest("NINCS-ILYEN")));
    }

    [TestMethod]
    public async Task Store_User_Should_Count_Only_The_Store_Inventory_Of_Its_Own_Store()
    {
        _database.UseItUser();
        var asset = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var storeInventory = await StartAsync(InventoryType.Store);
        var otherIt = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(_otherStore.Id, InventoryType.Store, [AssetType.PDT], DueDate, null));

        _database.UseStoreUser(_store.Id);
        var handler = _database.CountHandler();

        var item = await handler.MarkItemAsync(
            storeInventory.Id,
            storeInventory.Items.Single().Id,
            new MarkInventoryItemRequest(InventoryItemResult.Found, null));
        Assert.AreEqual(InventoryItemResult.Found, item.Result);
        Assert.AreEqual(asset.Id, item.AssetId);

        await Assert.ThrowsExactlyAsync<InventoryAccessDeniedException>(
            () => handler.SubmitAsync(otherIt.Id));
        await Assert.ThrowsExactlyAsync<InventoryAccessDeniedException>(
            () => _database.DetailsHandler().HandleAsync(otherIt.Id));

        var submitted = await handler.SubmitAsync(storeInventory.Id);
        Assert.AreEqual(InventoryStatus.Submitted, submitted.Status);
        Assert.IsFalse(submitted.CanManage);

        await Assert.ThrowsExactlyAsync<InventoryAccessDeniedException>(
            () => _database.ReviewHandler().ApproveAsync(storeInventory.Id));
    }

    [TestMethod]
    public async Task Store_User_Should_Not_Count_An_It_Inventory()
    {
        _database.UseItUser();
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var inventory = await StartAsync(InventoryType.It);

        _database.UseStoreUser(_store.Id);

        var details = await _database.DetailsHandler().HandleAsync(inventory.Id);
        Assert.IsFalse(details.CanCount);

        await Assert.ThrowsExactlyAsync<InventoryAccessDeniedException>(
            () => _database.CountHandler().ScanAsync(inventory.Id, new ScanInventoryItemRequest("SN-00001")));
    }

    [TestMethod]
    public async Task List_Should_Limit_Store_Users_To_Their_Own_Store()
    {
        _database.UseItUser();
        await StartAsync(InventoryType.It);
        await _database.StartHandler().HandleAsync(new CreateInventoryRequest(_otherStore.Id, InventoryType.It, null, DueDate, null));

        Assert.AreEqual(2, (await _database.ListHandler().HandleAsync(new InventoryListFilter())).Items.Count);

        _database.UseStoreUser(_store.Id);
        var own = await _database.ListHandler().HandleAsync(new InventoryListFilter());
        var other = await _database.ListHandler().HandleAsync(new InventoryListFilter(StoreId: _otherStore.Id));

        Assert.AreEqual("101", own.Items.Single().StoreNumber);
        Assert.AreEqual(0, other.Items.Count);
    }

    [TestMethod]
    public async Task Review_Should_Submit_Send_Back_Approve_And_Notify()
    {
        _database.UseItUser();
        var found = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var inventory = await StartAsync(InventoryType.It);
        var count = _database.CountHandler();
        var review = _database.ReviewHandler();

        await count.ScanAsync(inventory.Id, new ScanInventoryItemRequest(found.SerialNumber));
        var submitted = await count.SubmitAsync(inventory.Id);
        Assert.AreEqual(1, submitted.Counts.MissingCount);
        Assert.IsTrue(submitted.Items.Single(item => item.Result == InventoryItemResult.Missing).MissingBySubmission);

        var reopened = await review.ReopenAsync(inventory.Id);
        Assert.AreEqual(InventoryStatus.InProgress, reopened.Status);
        Assert.AreEqual(1, reopened.Counts.PendingCount);

        await count.SubmitAsync(inventory.Id);
        var approved = await review.ApproveAsync(inventory.Id);

        Assert.AreEqual(InventoryStatus.Approved, approved.Status);
        Assert.AreEqual("IT Elek", approved.ClosedByUserName);
        Assert.IsFalse(approved.CanCount);
        Assert.IsFalse(approved.CanManage);
        CollectionAssert.AreEqual(new[] { "started", "closed" }, _database.Notifications.Sent.Select(sent => sent.Kind).ToArray());

        var preview = await _database.PreviewHandler().HandleAsync(_store.Id);
        Assert.IsNull(preview.OpenInventory);
        Assert.AreEqual(InventoryType.It, preview.Rows.Single(row => row.AssetType == AssetType.PDT).LastInventoryType);
    }

    [TestMethod]
    public async Task Details_Should_Flag_Assets_That_Changed_Since_The_Start()
    {
        _database.UseItUser();
        var asset = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store);
        var inventory = await StartAsync(InventoryType.It);

        var tracked = await _database.DbContext.Assets.FindAsync(asset.Id);
        typeof(Asset).GetProperty(nameof(Asset.AssetStatus))!.SetValue(tracked, AssetStatus.Route_To_HQ);
        await _database.DbContext.SaveChangesAsync();

        var details = await _database.DetailsHandler().HandleAsync(inventory.Id);
        var item = details.Items.Single();

        Assert.IsTrue(item.ChangedSinceStart);
        Assert.AreEqual(AssetStatus.In_Store, item.AssetStatusAtStart);
        Assert.AreEqual(AssetStatus.Route_To_HQ, item.CurrentAssetStatus);
    }

    [TestMethod]
    public async Task Details_Should_Return_Inventory_Numbers_Only_On_It_Inventories_To_It()
    {
        _database.UseItUser();
        var asset = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store, rfidTagId: "E2000017221101441890");
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Service);
        var itInventory = await StartAsync(InventoryType.It);

        Assert.AreEqual(asset.InventoryNumber, itInventory.Items.Single().InventoryNumber);
        Assert.AreEqual("E2000017221101441890", itInventory.Items.Single().RfidTagId);
        Assert.IsNotNull(itInventory.InactiveAssets.Single().InventoryNumber);

        var scanned = await _database.CountHandler().ScanAsync(itInventory.Id, new ScanInventoryItemRequest(asset.SerialNumber));
        Assert.AreEqual(asset.InventoryNumber, scanned.Item.InventoryNumber);

        // A store user never receives the inventory numbers, not even of an IT inventory.
        _database.UseStoreUser(_store.Id);
        var asStoreUser = await _database.DetailsHandler().HandleAsync(itInventory.Id);
        Assert.IsNull(asStoreUser.Items.Single().InventoryNumber);
        Assert.IsNull(asStoreUser.InactiveAssets.Single().InventoryNumber);
        Assert.AreEqual("E2000017221101441890", asStoreUser.Items.Single().RfidTagId);
    }

    [TestMethod]
    public async Task Store_Inventory_Should_Not_Return_Inventory_Numbers_To_Anyone()
    {
        _database.UseItUser();
        var asset = await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Store, rfidTagId: "E2000017221101441891");
        await _database.AddAssetAsync(_store.Id, AssetType.PDT, AssetStatus.In_Service);
        var storeInventory = await StartAsync(InventoryType.Store);

        Assert.IsNull(storeInventory.Items.Single().InventoryNumber);
        Assert.IsNull(storeInventory.InactiveAssets.Single().InventoryNumber);
        Assert.AreEqual("E2000017221101441891", storeInventory.Items.Single().RfidTagId);

        _database.UseStoreUser(_store.Id);
        var handler = _database.CountHandler();

        var scanned = await handler.ScanAsync(storeInventory.Id, new ScanInventoryItemRequest("E2000017221101441891"));
        Assert.AreEqual(asset.Id, scanned.Item.AssetId);
        Assert.IsNull(scanned.Item.InventoryNumber);

        var marked = await handler.MarkItemAsync(
            storeInventory.Id,
            scanned.Item.Id,
            new MarkInventoryItemRequest(InventoryItemResult.Missing, null));
        Assert.IsNull(marked.InventoryNumber);

        var details = await _database.DetailsHandler().HandleAsync(storeInventory.Id);
        Assert.IsNull(details.Items.Single().InventoryNumber);
    }

    private Task<InventoryDetailsResponse> StartAsync(InventoryType type) =>
        _database.StartHandler().HandleAsync(new CreateInventoryRequest(
            _store.Id,
            type,
            type == InventoryType.Store ? [AssetType.PDT] : null,
            DueDate,
            null));
}
