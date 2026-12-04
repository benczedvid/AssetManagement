using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Infrastructure.Persistence.Repositories;
using AssetManagement.Tests.Builders;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Tests.Application.Stores.AssetTargets;

/// <summary>
/// An in-memory SQLite database with the store and store asset target repositories.
/// </summary>
internal sealed class StoreAssetTestDatabase : IAsyncDisposable
{
    private int _serialCounter;

    private StoreAssetTestDatabase(SqliteConnection connection, AppDbContext dbContext)
    {
        Connection = connection;
        DbContext = dbContext;
        StoreRepository = new StoreRepository(dbContext);
        TargetRepository = new StoreAssetTargetRepository(dbContext);
    }

    public SqliteConnection Connection { get; }
    public AppDbContext DbContext { get; }
    public StoreRepository StoreRepository { get; }
    public StoreAssetTargetRepository TargetRepository { get; }

    public static async Task<StoreAssetTestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        return new StoreAssetTestDatabase(connection, dbContext);
    }

    public async Task<Store> AddStoreAsync(string storeNumber, string name = "Teszt áruház")
    {
        var store = new StoreBuilder().WithStoreNumber(storeNumber).WithName(name).Build();
        DbContext.Stores.Add(store);
        await DbContext.SaveChangesAsync();

        return store;
    }

    public async Task AddAssetsAsync(Guid storeId, AssetType assetType, AssetStatus assetStatus, int count)
    {
        for (var i = 0; i < count; i++)
        {
            _serialCounter++;

            var asset = new AssetBuilder()
                .WithAssetType(assetType)
                .WithAssetStatus(assetStatus)
                .WithAssignedStoreId(storeId)
                .WithSerialNumber($"SN-{_serialCounter:D5}")
                .WithAssetName($"ASSET-{_serialCounter:D5}")
                .WithoutRfidTag()
                .WithoutVendor()
                .WithoutAssignedUser()
                .WithMacAddress(null)
                .WithWiFiMacAddress(null)
                .WithImei(null)
                .WithAssignedEmployeeNumber(null)
                .Build();

            DbContext.Assets.Add(asset);
        }

        await DbContext.SaveChangesAsync();
    }

    public async Task AddTargetAsync(Guid storeId, AssetType assetType, int targetCount)
    {
        DbContext.StoreAssetTargets.Add(StoreAssetTarget.Create(storeId, assetType, targetCount));
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await Connection.DisposeAsync();
    }
}
