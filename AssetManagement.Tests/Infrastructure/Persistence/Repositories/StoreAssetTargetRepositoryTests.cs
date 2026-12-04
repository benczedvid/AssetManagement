using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Infrastructure.Persistence.Repositories;
using AssetManagement.Tests.Application.Stores.AssetTargets;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Tests.Infrastructure.Persistence.Repositories;

[TestClass]
public sealed class StoreAssetTargetRepositoryTests
{
    private StoreAssetTestDatabase _database = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _database = await StoreAssetTestDatabase.CreateAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _database.DisposeAsync();
    }

    [TestMethod]
    public void Constructor_Should_Throw_When_DbContext_Is_Null()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new StoreAssetTargetRepository(null!));
    }

    [TestMethod]
    public async Task GetAssetCountsAsync_Should_Split_Active_And_Inactive_And_Skip_Disposed()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 3);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.Used_In_Store, 2);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Service, 1);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.Route_To_HQ, 1);
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.Disposed, 4);
        await _database.AddAssetsAsync(store.Id, AssetType.Notebook, AssetStatus.In_HQ, 1);

        var counts = await _database.TargetRepository.GetAssetCountsAsync(store.Id);

        var pdt = counts.Single(count => count.AssetType == AssetType.PDT);
        Assert.AreEqual(5, pdt.ActiveCount);
        Assert.AreEqual(2, pdt.InactiveCount);

        var notebook = counts.Single(count => count.AssetType == AssetType.Notebook);
        Assert.AreEqual(0, notebook.ActiveCount);
        Assert.AreEqual(1, notebook.InactiveCount);
    }

    [TestMethod]
    public async Task GetAssetCountsAsync_Should_Not_Return_Only_Disposed_Types()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.Monitor, AssetStatus.Disposed, 2);

        var counts = await _database.TargetRepository.GetAssetCountsAsync(store.Id);

        Assert.IsEmpty(counts);
    }

    [TestMethod]
    public async Task GetAssetCountsAsync_Should_Filter_By_Store_When_Store_Id_Is_Given()
    {
        var store = await _database.AddStoreAsync("101");
        var otherStore = await _database.AddStoreAsync("102");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 1);
        await _database.AddAssetsAsync(otherStore.Id, AssetType.PDT, AssetStatus.In_Store, 2);

        var storeCounts = await _database.TargetRepository.GetAssetCountsAsync(store.Id);
        var allCounts = await _database.TargetRepository.GetAssetCountsAsync(null);

        Assert.HasCount(1, storeCounts);
        Assert.AreEqual(1, storeCounts[0].ActiveCount);
        Assert.HasCount(2, allCounts);
        Assert.AreEqual(2, allCounts.Single(count => count.StoreId == otherStore.Id).ActiveCount);
    }

    [TestMethod]
    public async Task AddAsync_And_GetByStoreIdAsync_Should_Persist_Target()
    {
        var store = await _database.AddStoreAsync("101");

        await _database.TargetRepository.AddAsync(StoreAssetTarget.Create(store.Id, AssetType.PDT, 45));
        await _database.TargetRepository.SaveChangesAsync();

        var targets = await _database.TargetRepository.GetByStoreIdAsync(store.Id);

        Assert.HasCount(1, targets);
        Assert.AreEqual(AssetType.PDT, targets[0].AssetType);
        Assert.AreEqual(45, targets[0].TargetCount);
    }

    [TestMethod]
    public async Task SaveChangesAsync_Should_Reject_Duplicate_Store_And_Asset_Type()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 1);

        await _database.TargetRepository.AddAsync(StoreAssetTarget.Create(store.Id, AssetType.PDT, 2));

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _database.TargetRepository.SaveChangesAsync());
    }

    [TestMethod]
    public async Task Remove_Should_Delete_Target()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 1);

        var tracked = await _database.TargetRepository.GetForUpdateByStoreIdAsync(store.Id);
        _database.TargetRepository.Remove(tracked.Single());
        await _database.TargetRepository.SaveChangesAsync();

        Assert.IsEmpty(await _database.TargetRepository.GetAllAsync());
    }
}
