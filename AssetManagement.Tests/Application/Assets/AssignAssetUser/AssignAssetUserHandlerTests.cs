using AssetManagement.Application.Assets;
using AssetManagement.Application.Assets.AssignAssetUser;
using AssetManagement.Application.Users;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Assets.Exceptions;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;

namespace AssetManagement.Tests.Application.Assets.AssignAssetUser
{
    [TestClass]
    public sealed class AssignAssetUserHandlerTests
    {
        private FakeAssetRepository _assetRepository = null!;
        private FakeApplicationUserRepository _userRepository = null!;
        private FakeStoreRepository _storeRepository = null!;
        private Store _headquarters = null!;
        private Store _store = null!;
        private FakeAssetHistoryRepository _assetHistoryRepository = null!;
        private FakeUserAccessScopeResolver _userAccessScopeResolver = null!;
        private FakeCurrentApplicationUserResolver _currentApplicationUserResolver = null!;
        private FakeAssetOperationExecutor _assetOperationExecutor = null!;
        private AssignAssetUserHandler _handler = null!;

        [TestInitialize]
        public void Initialize()
        {
            _assetRepository = new FakeAssetRepository();
            _userRepository = new FakeApplicationUserRepository();
            _storeRepository = new FakeStoreRepository();
            _headquarters = new StoreBuilder().WithStoreNumber("999").WithName("Központ").Build();
            _store = new StoreBuilder().WithStoreNumber("321").Build();
            _storeRepository.Seed(_headquarters);
            _storeRepository.Seed(_store);
            _assetHistoryRepository = new FakeAssetHistoryRepository();
            _userAccessScopeResolver = new FakeUserAccessScopeResolver();
            _currentApplicationUserResolver = new FakeCurrentApplicationUserResolver();
            _assetOperationExecutor = new FakeAssetOperationExecutor();

            _userAccessScopeResolver.SetGlobalScope();
            _currentApplicationUserResolver.SetCurrentUser(
                new ApplicationUserBuilder().AsApplicationAdministrator().WithDisplayName("Admin").Build());

            _handler = new AssignAssetUserHandler(
                _assetRepository,
                _userRepository,
                _storeRepository,
                _assetHistoryRepository,
                _userAccessScopeResolver,
                _currentApplicationUserResolver,
                _assetOperationExecutor);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Assign_User_And_Record_History()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).WithDisplayName("Kiss Anna").Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().Build();
            _assetRepository.Seed(asset);

            var response = await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual(user.Id, asset.AssignedUserId);
            Assert.AreEqual(user.Id, response.AssignedUserId);
            Assert.AreEqual("Kiss Anna", response.AssignedUserName);
            Assert.AreEqual(1, _assetOperationExecutor.ExecuteCallCount);
            Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);

            var history = _assetHistoryRepository.AssetHistories.Single(h => h.PropertyName == nameof(Asset.AssignedUserId));
            Assert.AreEqual(nameof(Asset.AssignedUserId), history.PropertyName);
            Assert.IsNull(history.OldValue);
            Assert.AreEqual("Kiss Anna", history.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Allow_Inactive_User()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).AsInactive().WithDisplayName("Inaktív Béla").Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual(user.Id, asset.AssignedUserId);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Reassign_From_Another_User()
        {
            var previousUser = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).WithDisplayName("Régi").Build();
            var newUser = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).WithDisplayName("Új").Build();
            _userRepository.Seed(previousUser, newUser);
            var asset = new AssetBuilder().WithAssignedUserId(previousUser.Id).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(newUser.Id));

            Assert.AreEqual(newUser.Id, asset.AssignedUserId);
            var history = _assetHistoryRepository.AssetHistories.Single(h => h.PropertyName == nameof(Asset.AssignedUserId));
            Assert.AreEqual("Régi", history.OldValue);
            Assert.AreEqual("Új", history.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Unassign_When_UserId_Is_Null()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).WithDisplayName("Kiss Anna").Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithAssignedUserId(user.Id).Build();
            _assetRepository.Seed(asset);

            var response = await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(null));

            Assert.IsNull(asset.AssignedUserId);
            Assert.IsNull(response.AssignedUserId);
            var history = _assetHistoryRepository.AssetHistories.Single();
            Assert.AreEqual("Kiss Anna", history.OldValue);
            Assert.IsNull(history.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Record_History_When_Unchanged()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithAssignedUserId(user.Id).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual(0, _assetHistoryRepository.AssetHistories.Count);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Change_Employee_Checkout()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder()
                .WithoutAssignedUser()
                .WithAssignedEmployeeNumber("12345")
                .Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual("12345", asset.AssignedEmployeeNumber);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_User_Does_Not_Exist()
        {
            var asset = new AssetBuilder().WithoutAssignedUser().Build();
            _assetRepository.Seed(asset);

            await Assert.ThrowsExactlyAsync<ApplicationUserNotFoundException>(
                () => _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(Guid.NewGuid())));

            Assert.IsNull(asset.AssignedUserId);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Asset_Does_Not_Exist()
        {
            await Assert.ThrowsExactlyAsync<AssetNotFoundException>(
                () => _handler.HandleAsync(Guid.NewGuid(), new AssignAssetUserRequest(null)));
        }

        [TestMethod]
        public async Task HandleAsync_Should_Hide_Asset_Outside_Store_Scope()
        {
            var asset = new AssetBuilder().WithoutAssignedUser().Build();
            _assetRepository.Seed(asset);
            _userAccessScopeResolver.SetStoreScope(Guid.NewGuid());

            await Assert.ThrowsExactlyAsync<AssetNotFoundException>(
                () => _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(null)));
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Asset_Is_Disposed()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder()
                .WithoutAssignedUser()
                .WithAssetStatus(AssetStatus.Disposed)
                .Build();
            _assetRepository.Seed(asset);

            await Assert.ThrowsExactlyAsync<AssetStateConflictException>(
                () => _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id)));

            Assert.AreEqual(0, _assetHistoryRepository.AssetHistories.Count);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Set_Central_Use_For_Headquarters_User_And_Record_Status_History()
        {
            var user = new ApplicationUserBuilder().AsCentralUser().WithStoreId(_headquarters.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().WithAssetStatus(AssetStatus.In_HQ).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual(AssetStatus.Used_In_HQ, asset.AssetStatus);
            var statusHistory = _assetHistoryRepository.AssetHistories.Single(h => h.PropertyName == nameof(Asset.AssetStatus));
            Assert.AreEqual(nameof(AssetStatus.In_HQ), statusHistory.OldValue);
            Assert.AreEqual(nameof(AssetStatus.Used_In_HQ), statusHistory.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Set_Store_Use_For_Store_User()
        {
            var user = new ApplicationUserBuilder().AsStoreManagement(_store.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().WithAssetStatus(AssetStatus.In_HQ).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id));

            Assert.AreEqual(AssetStatus.Used_In_Store, asset.AssetStatus);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_User_Has_No_Store()
        {
            var user = new ApplicationUserBuilder().AsCentralUser().Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().WithAssetStatus(AssetStatus.In_HQ).Build();
            _assetRepository.Seed(asset);

            await Assert.ThrowsExactlyAsync<ApplicationUserHasNoStoreException>(
                () => _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id)));

            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.In_HQ, asset.AssetStatus);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Asset_Is_In_Service()
        {
            var user = new ApplicationUserBuilder().WithStoreId(_headquarters.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithoutAssignedUser().WithAssetStatus(AssetStatus.In_Service).Build();
            _assetRepository.Seed(asset);

            await Assert.ThrowsExactlyAsync<AssetStateConflictException>(
                () => _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(user.Id)));

            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.In_Service, asset.AssetStatus);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Keep_Status_When_Unassigned()
        {
            var user = new ApplicationUserBuilder().AsStoreManagement(_store.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithAssignedUserId(user.Id).WithAssetStatus(AssetStatus.Used_In_Store).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(null));

            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.Used_In_Store, asset.AssetStatus);
            Assert.AreEqual(1, _assetHistoryRepository.AssetHistories.Count);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Send_Asset_To_Headquarters_On_Recapture()
        {
            var user = new ApplicationUserBuilder().AsStoreManagement(_store.Id).Build();
            _userRepository.Seed(user);
            var asset = new AssetBuilder().WithAssignedUserId(user.Id).WithAssetStatus(AssetStatus.Used_In_Store).Build();
            _assetRepository.Seed(asset);

            await _handler.HandleAsync(asset.Id, new AssignAssetUserRequest(null, Recapture: true));

            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.In_HQ, asset.AssetStatus);
            Assert.AreEqual(2, _assetHistoryRepository.AssetHistories.Count);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_UserId_Is_Empty()
        {
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => _handler.HandleAsync(Guid.NewGuid(), new AssignAssetUserRequest(Guid.Empty)));
        }
    }
}
