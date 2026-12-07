using AssetManagement.Application.Common.Interfaces.CaseNumbers;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Inventories.Notifications;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Infrastructure.Persistence.Repositories;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Application.Inventories;

/// <summary>
/// An in-memory SQLite database with the inventory handlers wired to the real repositories.
/// </summary>
internal sealed class InventoryTestDatabase : IAsyncDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);

    private readonly SequentialCaseNumberGenerator _caseNumberGenerator = new();
    private int _serialCounter;

    private InventoryTestDatabase(SqliteConnection connection, AppDbContext dbContext)
    {
        Connection = connection;
        DbContext = dbContext;
        InventoryRepository = new InventoryRepository(dbContext);
        StoreRepository = new StoreRepository(dbContext);
        AssetRepository = new AssetRepository(dbContext);
        StoreAssetRepository = new StoreAssetTargetRepository(dbContext);
        DetailsBuilder = new InventoryDetailsBuilder(AssetRepository, StoreRepository, InventoryRepository);
        TimeProvider = new FixedTimeProvider(Now);
    }

    public SqliteConnection Connection { get; }
    public AppDbContext DbContext { get; }
    public InventoryRepository InventoryRepository { get; }
    public StoreRepository StoreRepository { get; }
    public AssetRepository AssetRepository { get; }
    public StoreAssetTargetRepository StoreAssetRepository { get; }
    public InventoryDetailsBuilder DetailsBuilder { get; }
    public FixedTimeProvider TimeProvider { get; }
    public FakeCurrentApplicationUserResolver CurrentUser { get; } = new();
    public RecordingNotificationService Notifications { get; } = new();
    public IOptionsMonitor<InventoryOptions> Options { get; } = new TestOptionsMonitor<InventoryOptions>(new InventoryOptions());

    public static async Task<InventoryTestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        return new InventoryTestDatabase(connection, dbContext);
    }

    public ApplicationUser UseItUser()
    {
        var user = new ApplicationUserBuilder().AsApplicationAdministrator().WithDisplayName("IT Elek").Build();
        CurrentUser.SetCurrentUser(user);
        return user;
    }

    public ApplicationUser UseStoreUser(Guid storeId)
    {
        var user = new ApplicationUserBuilder().AsStoreManagement(storeId).WithDisplayName("Áruház Anna").Build();
        CurrentUser.SetCurrentUser(user);
        return user;
    }

    public StartInventoryHandler StartHandler() => new(
        StoreRepository, AssetRepository, InventoryRepository, _caseNumberGenerator,
        CurrentUser, Notifications, DetailsBuilder, Options, TimeProvider);

    public GetInventoryPreviewHandler PreviewHandler() => new(StoreRepository, StoreAssetRepository, InventoryRepository, CurrentUser);

    public GetInventoriesHandler ListHandler() => new(InventoryRepository, CurrentUser);

    public GetInventoryByIdHandler DetailsHandler() => new(InventoryRepository, CurrentUser, DetailsBuilder);

    public CountInventoryHandler CountHandler() => new(InventoryRepository, CurrentUser, DetailsBuilder, TimeProvider);

    public ReviewInventoryHandler ReviewHandler() => new(InventoryRepository, CurrentUser, Notifications, DetailsBuilder, TimeProvider);

    public async Task<Store> AddStoreAsync(string storeNumber, string name = "Teszt áruház")
    {
        var store = new StoreBuilder().WithStoreNumber(storeNumber).WithName(name).Build();
        DbContext.Stores.Add(store);
        await DbContext.SaveChangesAsync();

        return store;
    }

    public async Task<Asset> AddAssetAsync(Guid storeId, AssetType assetType, AssetStatus assetStatus, string? rfidTagId = null)
    {
        _serialCounter++;

        var asset = new AssetBuilder()
            .WithAssetType(assetType)
            .WithAssetStatus(assetStatus)
            .WithAssignedStoreId(storeId)
            .WithSerialNumber($"SN-{_serialCounter:D5}")
            .WithAssetName($"ASSET-{_serialCounter:D5}")
            .WithRfidTagId(rfidTagId)
            .WithoutVendor()
            .WithoutAssignedUser()
            .WithAssignedEmployeeNumber(null)
            .Build();

        DbContext.Assets.Add(asset);
        await DbContext.SaveChangesAsync();

        return asset;
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await Connection.DisposeAsync();
    }

    public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    public sealed class RecordingNotificationService : IInventoryNotificationService
    {
        public List<(string Kind, Inventory Inventory)> Sent { get; } = [];

        public Task NotifyStartedAsync(Inventory inventory, CancellationToken cancellationToken)
        {
            Sent.Add(("started", inventory));
            return Task.CompletedTask;
        }

        public Task NotifyClosedAsync(Inventory inventory, CancellationToken cancellationToken)
        {
            Sent.Add(("closed", inventory));
            return Task.CompletedTask;
        }

        public Task<int> SendDueRemindersAsync(CancellationToken cancellationToken) => Task.FromResult(0);
    }

    private sealed class SequentialCaseNumberGenerator : ICaseNumberGenerator
    {
        private int _next;

        public Task<string> GenerateAsync(string prefix, DateTime occurredAtUtc, CancellationToken cancellationToken = default)
        {
            _next++;
            return Task.FromResult($"{prefix}-{occurredAtUtc.Year:D4}-{_next:D6}");
        }
    }
}
