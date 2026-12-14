using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Users.SynchronizeEntraUsers;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Application.Users
{
    [TestClass]
    public sealed class SynchronizeEntraUsersHandlerTests
    {
        private static readonly Guid TenantId = Guid.NewGuid();

        private FakeEntraUserDirectory _directory = null!;
        private FakeEntraAppRoleAssignmentReader _roleReader = null!;
        private FakeEntraUserProfileService _profileService = null!;
        private FakeApplicationUserRepository _userRepository = null!;
        private FakeEntraUserSyncStateRepository _syncStateRepository = null!;
        private FakeEmployeeRepository _employeeRepository = null!;
        private FakeStoreRepository _storeRepository = null!;
        private SynchronizeEntraUsersOptions _options = null!;

        [TestInitialize]
        public void Initialize()
        {
            _directory = new FakeEntraUserDirectory { TenantId = TenantId };
            _roleReader = new FakeEntraAppRoleAssignmentReader();
            _profileService = new FakeEntraUserProfileService();
            _userRepository = new FakeApplicationUserRepository();
            _syncStateRepository = new FakeEntraUserSyncStateRepository();
            _employeeRepository = new FakeEmployeeRepository();
            _storeRepository = new FakeStoreRepository();
            _options = new SynchronizeEntraUsersOptions();
        }

        private SynchronizeEntraUsersHandler CreateHandler()
        {
            return new SynchronizeEntraUsersHandler(
                _directory,
                _roleReader,
                _profileService,
                _userRepository,
                _syncStateRepository,
                _employeeRepository,
                _storeRepository,
                TimeProvider.System,
                new TestOptionsMonitor<SynchronizeEntraUsersOptions>(_options),
                NullLogger<SynchronizeEntraUsersHandler>.Instance);
        }

        private static EntraUserProfile Profile(
            Guid id,
            string displayName = "Teszt Elek",
            bool enabled = true,
            string? employeeNumber = null,
            string? department = "IT")
        {
            return new EntraUserProfile(
                EntraObjectId: id,
                EmployeeNumber: employeeNumber,
                FirstName: "Elek",
                LastName: "Teszt",
                DisplayName: displayName,
                Mail: "teszt.elek@example.com",
                Department: department,
                JobTitle: "Munkatárs",
                MobilePhone: null,
                IsAccountEnabled: enabled);
        }

        private static EntraUserChange Changed(EntraUserProfile profile, bool isMember = true)
        {
            return new EntraUserChange(profile.EntraObjectId, IsRemoved: false, IsMember: isMember, Profile: profile);
        }

        private static EntraUserChange Removed(Guid id)
        {
            return new EntraUserChange(id, IsRemoved: true, IsMember: false, Profile: null);
        }

        private ApplicationUser SeedUser(Guid id, Action<ApplicationUserBuilder>? configure = null)
        {
            var builder = new ApplicationUserBuilder()
                .WithEntraObjectId(id)
                .WithEntraTenantId(TenantId)
                .AsCentralUser()
                .AsActive();

            configure?.Invoke(builder);

            var user = builder.Build();
            _userRepository.Seed(user);

            return user;
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_Member_Without_Role_As_Inactive_Unknown()
        {
            var id = Guid.NewGuid();
            _directory.Enqueue(Changed(Profile(id, department: "Pénzügy")));

            var result = await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(id, user.EntraObjectId);
            Assert.AreEqual(TenantId, user.EntraTenantId);
            Assert.AreEqual(ApplicationRole.Unknown, user.Role);
            Assert.IsFalse(user.IsActive);
            Assert.AreEqual("Pénzügy", user.Department);
            Assert.AreEqual(1, result.Created);
            Assert.IsTrue(result.WasFullSynchronization);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_User_With_Assigned_Role_As_Active()
        {
            var id = Guid.NewGuid();
            _directory.Enqueue(Changed(Profile(id)));
            _roleReader.Assign(id, "CentralUser");

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(ApplicationRole.CentralUser, user.Role);
            Assert.IsTrue(user.IsActive);
            Assert.IsNull(user.StoreId);
        }

        [TestMethod]
        [DataRow("ApplicationAdministrator")]
        [DataRow("CentralUser")]
        [DataRow("HotlineAgent")]
        public async Task HandleAsync_Should_Assign_Headquarters_Store_To_Central_Role(string role)
        {
            var id = Guid.NewGuid();
            var headquarters = new StoreBuilder().WithStoreNumber("999").Build();
            _storeRepository.Seed(headquarters);
            _directory.Enqueue(Changed(Profile(id)));
            _roleReader.Assign(id, role);

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(headquarters.Id, user.StoreId);
            Assert.IsTrue(user.IsActive);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Assign_Headquarters_Store_To_Existing_Central_User()
        {
            var id = Guid.NewGuid();
            var headquarters = new StoreBuilder().WithStoreNumber("999").Build();
            _storeRepository.Seed(headquarters);
            var user = SeedUser(id);
            _directory.Enqueue(Changed(Profile(id)));
            _roleReader.Assign(id, "CentralUser");

            await CreateHandler().HandleAsync();

            Assert.AreEqual(headquarters.Id, user.StoreId);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Assign_Store_From_Employee_Number_For_Store_Scoped_Role()
        {
            var id = Guid.NewGuid();
            var store = new StoreBuilder().WithStoreNumber("1234").Build();
            _storeRepository.Seed(store);
            _employeeRepository.Seed(new EmployeeBuilder().WithEmployeeNumber("E001").WithStoreNumber("1234").Build());
            _directory.Enqueue(Changed(Profile(id, employeeNumber: "E001")));
            _roleReader.Assign(id, "StoreManagement");

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(ApplicationRole.StoreManagement, user.Role);
            Assert.AreEqual(store.Id, user.StoreId);
            Assert.IsTrue(user.IsActive);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_Store_Scoped_User_Inactive_When_Store_Cannot_Be_Resolved()
        {
            var id = Guid.NewGuid();
            _directory.Enqueue(Changed(Profile(id, employeeNumber: "UNKNOWN")));
            _roleReader.Assign(id, "StoreAdministrator");

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(ApplicationRole.StoreAdministrator, user.Role);
            Assert.IsNull(user.StoreId);
            Assert.IsFalse(user.IsActive);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Skip_Guests_And_Disabled_Accounts_Without_Role()
        {
            _directory.Enqueue(
                Changed(Profile(Guid.NewGuid()), isMember: false),
                Changed(Profile(Guid.NewGuid(), enabled: false)));

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual(0, _userRepository.Users.Count);
            Assert.AreEqual(2, result.Skipped);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_Guest_When_Guests_Are_Included()
        {
            _options = new SynchronizeEntraUsersOptions { IncludeGuestUsers = true };
            _directory.Enqueue(Changed(Profile(Guid.NewGuid()), isMember: false));

            await CreateHandler().HandleAsync();

            Assert.AreEqual(1, _userRepository.Users.Count);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Update_Profile_Of_Existing_User()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id);
            _roleReader.Assign(id, "CentralUser");
            _directory.Enqueue(Changed(Profile(id, displayName: "Új Név", department: "Logisztika")));

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual("Új Név", user.DisplayName);
            Assert.AreEqual("Logisztika", user.Department);
            Assert.AreEqual(ApplicationRole.CentralUser, user.Role);
            Assert.IsTrue(user.IsActive);
            Assert.AreEqual(1, result.Updated);
            Assert.AreEqual(0, _userRepository.AddCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Deactivate_Removed_User()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id);
            _roleReader.Assign(id, "CentralUser");
            _directory.Enqueue(Removed(id));

            var result = await CreateHandler().HandleAsync();

            Assert.IsFalse(user.IsActive);
            Assert.AreEqual(1, result.Deactivated);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Deactivate_Disabled_Account()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id);
            _roleReader.Assign(id, "CentralUser");
            _directory.Enqueue(Changed(Profile(id, enabled: false)));

            await CreateHandler().HandleAsync();

            Assert.IsFalse(user.IsActive);
            Assert.AreEqual(ApplicationRole.CentralUser, user.Role);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Apply_Role_Change_Of_User_Without_Profile_Change()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id);
            _roleReader.Assign(id, "HotlineAgent");
            _profileService.Seed(Profile(id));

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual(ApplicationRole.HotlineAgent, user.Role);
            Assert.IsTrue(user.IsActive);
            Assert.AreEqual(1, _profileService.GetByObjectIdCallCount);
            Assert.AreEqual(1, result.Updated);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Deactivate_User_Whose_Role_Was_Removed()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id);
            _profileService.Seed(Profile(id));

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual(ApplicationRole.Unknown, user.Role);
            Assert.IsFalse(user.IsActive);
            Assert.AreEqual(1, result.Deactivated);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Activate_Inactive_User_When_Role_Is_Assigned()
        {
            var id = Guid.NewGuid();
            var user = SeedUser(id, builder => builder.WithRole(ApplicationRole.Unknown).AsInactive());
            _roleReader.Assign(id, "ApplicationAdministrator");
            _profileService.Seed(Profile(id));

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual(ApplicationRole.ApplicationAdministrator, user.Role);
            Assert.IsTrue(user.IsActive);
            Assert.AreEqual(1, result.Activated);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Give_No_Role_When_Multiple_Roles_Are_Assigned()
        {
            var id = Guid.NewGuid();
            _directory.Enqueue(Changed(Profile(id)));
            _roleReader.Assign(id, "CentralUser", "HotlineAgent");

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(ApplicationRole.Unknown, user.Role);
            Assert.IsFalse(user.IsActive);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Ignore_Unknown_Role_Values()
        {
            var id = Guid.NewGuid();
            _directory.Enqueue(Changed(Profile(id)));
            _roleReader.Assign(id, "CentralUser", "SomeOtherRole");

            await CreateHandler().HandleAsync();

            Assert.AreEqual(ApplicationRole.CentralUser, _userRepository.Users.Single().Role);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_User_With_Role_Who_Is_Not_In_The_Change_Set()
        {
            var id = Guid.NewGuid();
            _roleReader.Assign(id, "CentralUser");
            _profileService.Seed(Profile(id));

            await CreateHandler().HandleAsync();

            var user = _userRepository.Users.Single();
            Assert.AreEqual(ApplicationRole.CentralUser, user.Role);
            Assert.IsTrue(user.IsActive);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Touch_Unchanged_Users()
        {
            var id = Guid.NewGuid();
            SeedUser(id);
            _roleReader.Assign(id, "CentralUser");

            var result = await CreateHandler().HandleAsync();

            Assert.AreEqual(0, _profileService.GetByObjectIdCallCount);
            Assert.AreEqual(0, result.Updated + result.Created + result.Deactivated + result.Activated + result.Skipped);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Save_Delta_Link_And_Use_It_Next_Time()
        {
            _directory.Enqueue("https://graph/delta?token=1");
            _directory.Enqueue("https://graph/delta?token=2");

            await CreateHandler().HandleAsync();
            var result = await CreateHandler().HandleAsync();

            CollectionAssert.AreEqual(
                new string?[] { null, "https://graph/delta?token=1" },
                _directory.RequestedDeltaLinks);
            Assert.AreEqual("https://graph/delta?token=2", _syncStateRepository.State!.DeltaLink);
            Assert.IsFalse(result.WasFullSynchronization);
            Assert.AreEqual(2, _userRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Run_Full_Synchronization_When_Delta_Link_Expired()
        {
            var state = EntraUserSyncState.CreateForUsers();
            state.RegisterSynchronization("https://graph/delta?token=old", true, DateTime.UtcNow);
            _syncStateRepository.State = state;
            _directory.ExpiredDeltaLinks.Add("https://graph/delta?token=old");
            _directory.Enqueue("https://graph/delta?token=new");

            var result = await CreateHandler().HandleAsync();

            CollectionAssert.AreEqual(
                new string?[] { "https://graph/delta?token=old", null },
                _directory.RequestedDeltaLinks);
            Assert.IsTrue(result.WasFullSynchronization);
            Assert.AreEqual("https://graph/delta?token=new", state.DeltaLink);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Tenant_Is_Not_Configured()
        {
            _directory.TenantId = Guid.Empty;

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => CreateHandler().HandleAsync());
        }

        [TestMethod]
        public async Task HandleAsync_Should_Truncate_Too_Long_Display_Name()
        {
            _directory.Enqueue(Changed(Profile(Guid.NewGuid(), displayName: new string('a', 256))));

            await CreateHandler().HandleAsync();

            Assert.AreEqual(200, _userRepository.Users.Single().DisplayName.Length);
        }

        private sealed class FakeEntraUserDirectory : IEntraUserDirectory
        {
            private readonly Queue<EntraUserChangeSet> _results = new();
            private int _deltaLinkCounter;

            public Guid TenantId { get; set; }
            public List<string?> RequestedDeltaLinks { get; } = [];
            public HashSet<string> ExpiredDeltaLinks { get; } = [];

            public void Enqueue(params EntraUserChange[] changes)
            {
                _results.Enqueue(new EntraUserChangeSet(changes, $"https://graph/delta?token=auto{++_deltaLinkCounter}", true));
            }

            public void Enqueue(string deltaLink)
            {
                _results.Enqueue(new EntraUserChangeSet([], deltaLink, true));
            }

            public Task<EntraUserChangeSet> GetUserChangesAsync(string? deltaLink, CancellationToken cancellationToken = default)
            {
                RequestedDeltaLinks.Add(deltaLink);

                if (deltaLink is not null && ExpiredDeltaLinks.Contains(deltaLink))
                {
                    throw new EntraUserDeltaLinkExpiredException();
                }

                var result = _results.Count > 0
                    ? _results.Dequeue()
                    : new EntraUserChangeSet([], "https://graph/delta?token=empty", true);

                return Task.FromResult(result with { IsFullSynchronization = deltaLink is null });
            }
        }

        private sealed class FakeEntraAppRoleAssignmentReader : IEntraAppRoleAssignmentReader
        {
            private readonly Dictionary<Guid, IReadOnlySet<string>> _roles = [];

            public void Assign(Guid entraObjectId, params string[] roleValues)
            {
                _roles[entraObjectId] = new HashSet<string>(roleValues, StringComparer.OrdinalIgnoreCase);
            }

            public Task<IReadOnlyDictionary<Guid, IReadOnlySet<string>>> GetUserRoleValuesAsync(CancellationToken cancellationToken = default)
            {
                return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlySet<string>>>(_roles);
            }
        }

        private sealed class FakeEntraUserSyncStateRepository : IEntraUserSyncStateRepository
        {
            public EntraUserSyncState? State { get; set; }

            public Task<EntraUserSyncState?> GetUsersStateAsync(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(State);
            }

            public Task AddAsync(EntraUserSyncState state, CancellationToken cancellationToken = default)
            {
                State = state;
                return Task.CompletedTask;
            }
        }
    }
}
