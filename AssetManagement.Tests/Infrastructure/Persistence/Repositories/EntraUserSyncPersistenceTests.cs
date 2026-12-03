using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Infrastructure.Persistence.Repositories;
using AssetManagement.Tests.Builders;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Tests.Infrastructure.Persistence.Repositories
{
    [TestClass]
    public sealed class EntraUserSyncPersistenceTests
    {
        private SqliteConnection _connection = null!;
        private DbContextOptions<AppDbContext> _options = null!;

        [TestInitialize]
        public void Initialize()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
            _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;

            using var context = new AppDbContext(_options);
            context.Database.EnsureCreated();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _connection.Dispose();
        }

        [TestMethod]
        public async Task SyncState_Should_Be_Persisted_And_Read_Back()
        {
            var synchronizedAt = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

            await using (var context = new AppDbContext(_options))
            {
                var repository = new EntraUserSyncStateRepository(context);
                Assert.IsNull(await repository.GetUsersStateAsync());

                var state = EntraUserSyncState.CreateForUsers();
                state.RegisterSynchronization("https://graph/delta?token=1", wasFullSynchronization: true, synchronizedAt);
                await repository.AddAsync(state);
                await context.SaveChangesAsync();
            }

            await using (var context = new AppDbContext(_options))
            {
                var state = await new EntraUserSyncStateRepository(context).GetUsersStateAsync();

                Assert.IsNotNull(state);
                Assert.AreEqual("https://graph/delta?token=1", state.DeltaLink);
                Assert.AreEqual(synchronizedAt, state.LastFullSynchronizationAtUtc);
                Assert.AreEqual(synchronizedAt, state.LastSynchronizationAtUtc);
            }
        }

        [TestMethod]
        public async Task GetAllByEntraTenantAsync_Should_Return_Tracked_Users_Of_The_Tenant_Only()
        {
            var tenantId = Guid.NewGuid();
            var user = new ApplicationUserBuilder().WithEntraTenantId(tenantId).Build();
            var otherTenantUser = new ApplicationUserBuilder().Build();

            await using (var context = new AppDbContext(_options))
            {
                context.ApplicationUsers.AddRange(user, otherTenantUser);
                await context.SaveChangesAsync();
            }

            await using (var context = new AppDbContext(_options))
            {
                var repository = new ApplicationUserRepository(context);

                var users = await repository.GetAllByEntraTenantAsync(tenantId);

                Assert.AreEqual(1, users.Count);
                var loaded = users[user.EntraObjectId];
                loaded.SynchronizeProfile("Új", "Név", "Új Név", null, null, null, null);
                await repository.SaveChangesAsync();
            }

            await using (var context = new AppDbContext(_options))
            {
                var reloaded = await context.ApplicationUsers.SingleAsync(candidate => candidate.Id == user.Id);
                Assert.AreEqual("Új Név", reloaded.DisplayName);
            }
        }
    }
}
