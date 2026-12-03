using AssetManagement.Application.Users;
using AssetManagement.Application.Users.GetApplicationUserDetails;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;

namespace AssetManagement.Tests.Application.Users.GetApplicationUserDetails
{
    [TestClass]
    public sealed class GetApplicationUserDetailsHandlerTests
    {
        private FakeApplicationUserRepository _userRepository = null!;
        private FakeAssetRepository _assetRepository = null!;
        private FakeStoreRepository _storeRepository = null!;
        private GetApplicationUserDetailsHandler _handler = null!;

        [TestInitialize]
        public void Initialize()
        {
            _userRepository = new FakeApplicationUserRepository();
            _assetRepository = new FakeAssetRepository();
            _storeRepository = new FakeStoreRepository();

            _handler = new GetApplicationUserDetailsHandler(_userRepository, _assetRepository, _storeRepository);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Return_User_With_Assigned_Assets()
        {
            var store = new StoreBuilder().WithStoreNumber("021").WithName("Budaörs").Build();
            _storeRepository.Seed(store);
            var user = new ApplicationUserBuilder().AsInactive().WithDisplayName("Kiss Anna").WithMail("anna@example.com").Build();
            var otherUser = new ApplicationUserBuilder().Build();
            _userRepository.Seed(user, otherUser);

            var laptop = new AssetBuilder().WithAssetName("Laptop").WithAssignedStoreId(store.Id).WithAssignedUserId(user.Id)
                .WithMacAddress("8C:16:45:2A:9B:E1").WithWiFiMacAddress("8C:16:45:2A:9B:E2").Build();
            var phone = new AssetBuilder().WithAssetName("Akku").WithAssignedStoreId(store.Id).WithAssignedUserId(user.Id).Build();
            var foreign = new AssetBuilder().WithAssignedUserId(otherUser.Id).Build();
            _assetRepository.Seed(laptop);
            _assetRepository.Seed(phone);
            _assetRepository.Seed(foreign);

            var response = await _handler.HandleAsync(user.Id);

            Assert.AreEqual("Kiss Anna", response.DisplayName);
            Assert.AreEqual("anna@example.com", response.Mail);
            Assert.IsFalse(response.IsActive);
            Assert.HasCount(2, response.Assets);
            Assert.AreEqual("Akku", response.Assets[0].AssetName);
            Assert.AreEqual("Laptop", response.Assets[1].AssetName);
            Assert.AreEqual("021", response.Assets[0].StoreNumber);
            Assert.AreEqual("Budaörs", response.Assets[0].StoreName);
            Assert.AreEqual("8C:16:45:2A:9B:E1", response.Assets[1].MacAddress);
            Assert.AreEqual("8C:16:45:2A:9B:E2", response.Assets[1].WiFiMacAddress);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_User_Does_Not_Exist()
        {
            await Assert.ThrowsExactlyAsync<ApplicationUserNotFoundException>(
                () => _handler.HandleAsync(Guid.NewGuid()));
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_UserId_Is_Empty()
        {
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => _handler.HandleAsync(Guid.Empty));
        }
    }
}
