using AssetManagement.Application.Stores;
using AssetManagement.Application.Stores.AssetTargets;
using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Tests.Application.Stores.AssetTargets;

[TestClass]
public sealed class StoreAssetSummaryHandlerTests
{
    private StoreAssetTestDatabase _database = null!;
    private GetStoreAssetSummaryHandler _getHandler = null!;
    private SetStoreAssetTargetsHandler _setHandler = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _database = await StoreAssetTestDatabase.CreateAsync();
        _getHandler = new GetStoreAssetSummaryHandler(_database.StoreRepository, _database.TargetRepository);
        _setHandler = new SetStoreAssetTargetsHandler(_database.StoreRepository, _database.TargetRepository);
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _database.DisposeAsync();
    }

    [TestMethod]
    public async Task Get_Should_Calculate_Total_And_Discrepancy()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 3);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Service, 1);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.Disposed, 2);
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 6);

        var summary = await _getHandler.HandleAsync(store.Id);

        var row = summary.Rows.Single();
        Assert.AreEqual(store.Id, summary.StoreId);
        Assert.AreEqual(AssetType.PDT, row.AssetType);
        Assert.AreEqual(3, row.ActiveCount);
        Assert.AreEqual(1, row.InactiveCount);
        Assert.AreEqual(4, row.TotalCount);
        Assert.AreEqual(6, row.TargetCount);
        Assert.AreEqual(-2, row.Discrepancy);
    }

    [TestMethod]
    public async Task Get_Should_Return_Null_Target_And_Discrepancy_When_No_Target_Is_Set()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.Monitor, AssetStatus.Used_In_Store, 2);

        var summary = await _getHandler.HandleAsync(store.Id);

        var row = summary.Rows.Single();
        Assert.IsNull(row.TargetCount);
        Assert.IsNull(row.Discrepancy);
        Assert.AreEqual(2, row.TotalCount);
    }

    [TestMethod]
    public async Task Get_Should_List_Target_Without_Assets_And_Skip_Types_Without_Either()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.Notebook, AssetStatus.Disposed, 1);
        await _database.AddTargetAsync(store.Id, AssetType.Printer, 3);

        var summary = await _getHandler.HandleAsync(store.Id);

        var row = summary.Rows.Single();
        Assert.AreEqual(AssetType.Printer, row.AssetType);
        Assert.AreEqual(0, row.TotalCount);
        Assert.AreEqual(-3, row.Discrepancy);
    }

    [TestMethod]
    public async Task Get_Should_Order_Rows_By_Asset_Type()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 1);
        await _database.AddAssetsAsync(store.Id, AssetType.DesktopComputer, AssetStatus.In_Store, 1);
        await _database.AddTargetAsync(store.Id, AssetType.Monitor, 1);

        var summary = await _getHandler.HandleAsync(store.Id);

        CollectionAssert.AreEqual(
            new[] { AssetType.DesktopComputer, AssetType.Monitor, AssetType.PDT },
            summary.Rows.Select(row => row.AssetType).ToArray());
    }

    [TestMethod]
    public async Task Get_Should_Throw_When_Store_Does_Not_Exist()
    {
        await Assert.ThrowsExactlyAsync<StoreNotFoundException>(() => _getHandler.HandleAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task Get_Should_Throw_When_Store_Id_Is_Empty()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _getHandler.HandleAsync(Guid.Empty));
    }

    [TestMethod]
    public async Task Set_Should_Create_Update_And_Remove_Targets()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 2);
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 1);
        await _database.AddTargetAsync(store.Id, AssetType.Monitor, 5);
        await _database.AddTargetAsync(store.Id, AssetType.Notebook, 4);

        var summary = await _setHandler.HandleAsync(store.Id, new SetStoreAssetTargetsRequest(
        [
            new StoreAssetTargetItemRequest(AssetType.PDT, 3),
            new StoreAssetTargetItemRequest(AssetType.Monitor, null),
            new StoreAssetTargetItemRequest(AssetType.Printer, 0)
        ]));

        CollectionAssert.AreEqual(
            new[] { AssetType.Notebook, AssetType.Printer, AssetType.PDT },
            summary.Rows.Select(row => row.AssetType).ToArray());
        Assert.AreEqual(-1, summary.Rows.Single(row => row.AssetType == AssetType.PDT).Discrepancy);
        Assert.AreEqual(0, summary.Rows.Single(row => row.AssetType == AssetType.Printer).TargetCount);
        Assert.AreEqual(4, summary.Rows.Single(row => row.AssetType == AssetType.Notebook).TargetCount);

        _database.DbContext.ChangeTracker.Clear();
        var stored = await _database.TargetRepository.GetByStoreIdAsync(store.Id);
        Assert.HasCount(3, stored);
        Assert.AreEqual(3, stored.Single(target => target.AssetType == AssetType.PDT).TargetCount);
    }

    [TestMethod]
    public async Task Set_Should_Keep_Row_With_Assets_After_Target_Is_Removed()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 2);
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 1);

        var summary = await _setHandler.HandleAsync(store.Id, new SetStoreAssetTargetsRequest(
            [new StoreAssetTargetItemRequest(AssetType.PDT, null)]));

        var row = summary.Rows.Single();
        Assert.IsNull(row.TargetCount);
        Assert.AreEqual(2, row.TotalCount);
    }

    [TestMethod]
    public async Task Set_Should_Reject_Unknown_Asset_Type()
    {
        var store = await _database.AddStoreAsync("101");

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _setHandler.HandleAsync(store.Id,
            new SetStoreAssetTargetsRequest([new StoreAssetTargetItemRequest(AssetType.Unknown, 1)])));
    }

    [TestMethod]
    public async Task Set_Should_Reject_Negative_Target()
    {
        var store = await _database.AddStoreAsync("101");

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _setHandler.HandleAsync(store.Id,
            new SetStoreAssetTargetsRequest([new StoreAssetTargetItemRequest(AssetType.PDT, -1)])));
    }

    [TestMethod]
    public async Task Set_Should_Reject_Duplicate_Asset_Types()
    {
        var store = await _database.AddStoreAsync("101");

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _setHandler.HandleAsync(store.Id,
            new SetStoreAssetTargetsRequest(
            [
                new StoreAssetTargetItemRequest(AssetType.PDT, 1),
                new StoreAssetTargetItemRequest(AssetType.PDT, 2)
            ])));
    }

    [TestMethod]
    public async Task Set_Should_Throw_When_Store_Does_Not_Exist()
    {
        await Assert.ThrowsExactlyAsync<StoreNotFoundException>(() => _setHandler.HandleAsync(Guid.NewGuid(),
            new SetStoreAssetTargetsRequest([new StoreAssetTargetItemRequest(AssetType.PDT, 1)])));
    }
}
