using AssetManagement.Application.Users.GetApplicationUsers;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;

namespace AssetManagement.Tests.Application.Users.GetApplicationUsers
{
    [TestClass]
    public sealed class GetApplicationUsersHandlerTests
    {
        private FakeApplicationUserRepository _repository = null!;
        private FakeStoreRepository _storeRepository = null!;
        private GetApplicationUsersHandler _handler = null!;

        [TestInitialize]
        public void Initialize()
        {
            _repository = new FakeApplicationUserRepository();
            _storeRepository = new FakeStoreRepository();
            _handler = new GetApplicationUsersHandler(_repository, _storeRepository);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_Repository_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(() => new GetApplicationUsersHandler(null!, _storeRepository));

            Assert.AreEqual("applicationUserRepository", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_StoreRepository_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(() => new GetApplicationUsersHandler(_repository, null!));

            Assert.AreEqual("storeRepository", exception.ParamName);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Map_Profile_Role_And_Store_Number()
        {
            var store = new StoreBuilder()
                .WithStoreNumber("0123")
                .Build();

            _storeRepository.Seed(store);

            var user = new ApplicationUserBuilder()
                .WithDisplayName("John Doe")
                .WithMail("john.doe@example.com")
                .WithDepartment("IT")
                .WithJobTitle("Rendszergazda")
                .WithMobilePhone("+36301234567")
                .AsStoreAdministrator(store.Id)
                .Build();

            _repository.Seed(user);

            var response = await _handler.HandleAsync(CancellationToken.None);

            var item = response.Single();
            Assert.AreEqual("john.doe@example.com", item.Mail);
            Assert.AreEqual(ApplicationRole.StoreAdministrator, item.Role);
            Assert.AreEqual("0123", item.StoreNumber);
            Assert.AreEqual("IT", item.Department);
            Assert.AreEqual("Rendszergazda", item.JobTitle);
            Assert.AreEqual("+36301234567", item.MobilePhone);
            Assert.IsNull(item.LastLoginAtUtc);
        }

        [TestMethod]
        public async Task HandleIncludingInactiveAsync_Should_Use_Repository_Method_That_Includes_Inactive_Users()
        {
            var inactiveUser = new ApplicationUserBuilder()
                .WithDisplayName("Inactive User")
                .WithRole(ApplicationRole.Unknown)
                .AsInactive()
                .Build();

            _repository.Seed(inactiveUser);

            var response = await _handler.HandleIncludingInactiveAsync(CancellationToken.None);

            Assert.AreEqual(1, _repository.GetAllIncludingInactiveCallCount);
            Assert.AreEqual(0, _repository.GetAllCallCount);
            Assert.IsFalse(response.Single().IsActive);
            Assert.AreEqual(ApplicationRole.Unknown, response.Single().Role);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Query_Stores_When_No_User_Has_Store()
        {
            var user = new ApplicationUserBuilder()
                .AsCentralUser()
                .Build();

            _repository.Seed(user);

            var response = await _handler.HandleAsync(CancellationToken.None);

            Assert.IsNull(response.Single().StoreNumber);
            Assert.AreEqual(0, _storeRepository.GetByIdsCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Return_Empty_List_When_No_Users_Exist()
        {
            var response = await _handler.HandleAsync(CancellationToken.None);

            Assert.IsNotNull(response);
            Assert.IsEmpty(response);
            Assert.AreEqual(1, _repository.GetAllCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Return_Id_And_DisplayName_Of_All_Users()
        {
            var firstUser = new ApplicationUserBuilder()
                .WithDisplayName("John Doe")
                .Build();

            var secondUser = new ApplicationUserBuilder()
                .WithDisplayName("Jane Smith")
                .AsInactive()
                .Build();

            _repository.Seed(firstUser, secondUser);

            var response = await _handler.HandleAsync(CancellationToken.None);

            Assert.HasCount(2, response);
            Assert.AreEqual("John Doe", response.Single(user => user.Id == firstUser.Id).DisplayName);
            Assert.AreEqual("Jane Smith", response.Single(user => user.Id == secondUser.Id).DisplayName);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Pass_CancellationToken_To_Repository()
        {
            using var cancellationTokenSource = new CancellationTokenSource();

            var cancellationToken = cancellationTokenSource.Token;

            await _handler.HandleAsync(cancellationToken);

            Assert.AreEqual(cancellationToken, _repository.LastGetAllCancellationToken);
        }
    }
}
