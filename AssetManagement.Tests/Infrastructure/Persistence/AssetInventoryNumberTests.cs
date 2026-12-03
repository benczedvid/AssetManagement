using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssetManagement.Tests.Infrastructure.Persistence;

/// <summary>
/// Verifies how the asset inventory number is generated and stored.
/// </summary>
[TestClass]
public sealed class AssetInventoryNumberTests
{
    private SqliteConnection _connection = null!;
    private DbContextOptions<AppDbContext> _sqliteOptions = null!;
    private Store _store = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _sqliteOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        await using var dbContext = new AppDbContext(_sqliteOptions);
        await dbContext.Database.EnsureCreatedAsync();

        _store = new StoreBuilder().Build();
        dbContext.Stores.Add(_store);
        await dbContext.SaveChangesAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _connection.DisposeAsync();
    }

    [TestMethod]
    public async Task SaveChanges_Should_Assign_First_Inventory_Number_As_One()
    {
        var asset = await SaveAssetAsync("INV-001");

        Assert.AreEqual(1, asset.InventoryNumber);
    }

    [TestMethod]
    public async Task SaveChanges_Should_Increase_Inventory_Number_By_One_For_Each_New_Asset()
    {
        var first = await SaveAssetAsync("INV-001");
        var second = await SaveAssetAsync("INV-002");
        var third = await SaveAssetAsync("INV-003");

        CollectionAssert.AreEqual(
            new[] { 1, 2, 3 },
            new[] { first.InventoryNumber, second.InventoryNumber, third.InventoryNumber });
    }

    [TestMethod]
    public async Task SaveChanges_Should_Assign_Distinct_Numbers_To_Assets_Saved_Together()
    {
        await using var dbContext = new AppDbContext(_sqliteOptions);

        var first = CreateAsset("INV-BATCH-001");
        var second = CreateAsset("INV-BATCH-002");

        dbContext.Assets.AddRange(first, second);
        await dbContext.SaveChangesAsync();

        CollectionAssert.AreEquivalent(new[] { 1, 2 }, new[] { first.InventoryNumber, second.InventoryNumber });
    }

    [TestMethod]
    public async Task SaveChanges_Should_Continue_From_Highest_Existing_Inventory_Number()
    {
        await SaveAssetAsync("INV-001");
        await SaveAssetAsync("INV-002");

        await using (var dbContext = new AppDbContext(_sqliteOptions))
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "UPDATE Assets SET InventoryNumber = 41 WHERE SerialNumber = 'INV-002'");
        }

        var next = await SaveAssetAsync("INV-003");

        Assert.AreEqual(42, next.InventoryNumber);
    }

    [TestMethod]
    public async Task Inventory_Number_Should_Be_Persisted_And_Read_Back()
    {
        var saved = await SaveAssetAsync("INV-READ-001");

        await using var dbContext = new AppDbContext(_sqliteOptions);
        var loaded = await dbContext.Assets.AsNoTracking().SingleAsync(asset => asset.Id == saved.Id);

        Assert.AreEqual(saved.InventoryNumber, loaded.InventoryNumber);
    }

    [TestMethod]
    public async Task Updating_Other_Asset_Data_Should_Not_Change_Inventory_Number()
    {
        var saved = await SaveAssetAsync("INV-UPDATE-001");
        await SaveAssetAsync("INV-UPDATE-002");

        await using (var dbContext = new AppDbContext(_sqliteOptions))
        {
            var asset = await dbContext.Assets.SingleAsync(item => item.Id == saved.Id);

            asset.UpdateDetails(
                assetName: "Renamed asset",
                assetType: asset.AssetType,
                assetStatus: asset.AssetStatus,
                manufacturer: asset.Manufacturer,
                model: asset.Model,
                assignedStoreId: asset.AssignedStoreId,
                rfidTagId: asset.RfidTagId,
                assignedUserId: null,
                macAddress: asset.MacAddress,
                wifiMacAddress: asset.WiFiMacAddress,
                imei: asset.Imei,
                operatingSystem: asset.OperatingSystem,
                operatingSystemVersion: asset.OperatingSystemVersion,
                warrantyEndDate: asset.WarrantyEndDate);

            await dbContext.SaveChangesAsync();
        }

        await using var verificationContext = new AppDbContext(_sqliteOptions);
        var reloaded = await verificationContext.Assets.AsNoTracking().SingleAsync(item => item.Id == saved.Id);

        Assert.AreEqual("Renamed asset", reloaded.AssetName);
        Assert.AreEqual(1, reloaded.InventoryNumber);
    }

    [TestMethod]
    public async Task Changing_Inventory_Number_Of_Saved_Asset_Should_Be_Rejected()
    {
        var saved = await SaveAssetAsync("INV-IMMUTABLE-001");

        await using var dbContext = new AppDbContext(_sqliteOptions);
        var asset = await dbContext.Assets.SingleAsync(item => item.Id == saved.Id);

        dbContext.Entry(asset).Property(item => item.InventoryNumber).CurrentValue = 999;

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
    }

    [TestMethod]
    public void SqlServer_Model_Should_Generate_Inventory_Number_From_A_Sequence_Starting_At_One()
    {
        using var dbContext = CreateSqlServerContext();
        var model = dbContext.GetService<IDesignTimeModel>().Model;

        var sequence = model.FindSequence("AssetInventoryNumbers", "dbo");

        Assert.IsNotNull(sequence);
        Assert.AreEqual(1L, sequence.StartValue);
        Assert.AreEqual(1, sequence.IncrementBy);
        Assert.AreEqual(typeof(int), sequence.Type);

        var property = model.FindEntityType(typeof(Asset))!.FindProperty(nameof(Asset.InventoryNumber))!;

        Assert.AreEqual("NEXT VALUE FOR dbo.AssetInventoryNumbers", property.GetDefaultValueSql());
        Assert.AreEqual(ValueGenerated.OnAdd, property.ValueGenerated);
        Assert.IsFalse(property.IsNullable);
        Assert.AreEqual(PropertySaveBehavior.Throw, property.GetAfterSaveBehavior());
    }

    [TestMethod]
    public void SqlServer_Model_Should_Have_Unique_Index_On_Inventory_Number()
    {
        using var dbContext = CreateSqlServerContext();
        var entityType = dbContext.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Asset))!;

        var index = entityType.GetIndexes()
            .Single(item => item.Properties.Single().Name == nameof(Asset.InventoryNumber));

        Assert.IsTrue(index.IsUnique);
        Assert.AreEqual("UX_Assets_InventoryNumber", index.GetDatabaseName());
    }

    [TestMethod]
    public void SqlServer_Migration_Should_Number_Existing_Assets_And_Restart_Sequence()
    {
        using var dbContext = CreateSqlServerContext();
        var migrator = dbContext.GetService<IMigrator>();

        var script = migrator.GenerateScript(
            fromMigration: "20261126145517_MakeContactStandalone",
            toMigration: "20261203090740_AddAssetInventoryNumber");

        var createSequence = script.IndexOf("CREATE SEQUENCE [dbo].[AssetInventoryNumbers] AS int START WITH 1", StringComparison.Ordinal);
        var addNullableColumn = script.IndexOf("ADD [InventoryNumber] int NULL", StringComparison.Ordinal);
        var batchedStatements = script.IndexOf("EXEC(N'", StringComparison.Ordinal);
        var backfill = script.IndexOf("ROW_NUMBER() OVER (ORDER BY CreatedAtUtc, Id)", StringComparison.Ordinal);
        var restart = script.IndexOf("ALTER SEQUENCE dbo.AssetInventoryNumbers RESTART WITH", StringComparison.Ordinal);
        var makeRequired = script.IndexOf("ALTER COLUMN InventoryNumber int NOT NULL", StringComparison.Ordinal);
        var addDefault = script.IndexOf("DF_Assets_InventoryNumber DEFAULT (NEXT VALUE FOR dbo.AssetInventoryNumbers) FOR InventoryNumber", StringComparison.Ordinal);
        var uniqueIndex = script.IndexOf("CREATE UNIQUE INDEX UX_Assets_InventoryNumber", StringComparison.Ordinal);

        int[] positions = [createSequence, addNullableColumn, batchedStatements, backfill, restart, makeRequired, addDefault, uniqueIndex];

        Assert.IsTrue(positions.All(position => position >= 0), script);
        Assert.IsFalse(script.Contains("[InventoryNumber] int NOT NULL", StringComparison.Ordinal) && script.IndexOf("[InventoryNumber] int NOT NULL", StringComparison.Ordinal) < batchedStatements, "No statement may reference the new column outside the batched EXEC.");
        CollectionAssert.AreEqual(positions.Order().ToArray(), positions, "The migration steps must run in this order.");
    }

    private async Task<Asset> SaveAssetAsync(string serialNumber)
    {
        await using var dbContext = new AppDbContext(_sqliteOptions);

        var asset = CreateAsset(serialNumber);

        dbContext.Assets.Add(asset);
        await dbContext.SaveChangesAsync();

        return asset;
    }

    private Asset CreateAsset(string serialNumber)
    {
        return new AssetBuilder()
            .WithSerialNumber(serialNumber)
            .WithAssignedStoreId(_store.Id)
            .WithoutAssignedUser()
            .WithAssignedEmployeeNumber(null)
            .WithoutVendor()
            .Build();
    }

    private static AppDbContext CreateSqlServerContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=AssetManagementModelTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }
}
