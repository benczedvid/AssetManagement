
using AssetManagement.Application.Assets.CreateAsset;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Domain.Entities.Vendors;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.AssetControllers
{
    [TestClass]
    public sealed class CreateAssetEndpointTests
    {
        private AssetManagementWebApplicationFactory _applicationFactory = null!;
        private HttpClient _httpClient = null!;
        private JsonSerializerOptions _jsonOptions = null!;
        private Guid _modelId;

        [TestInitialize]
        public async Task Initialize()
        {
            _applicationFactory = new AssetManagementWebApplicationFactory();
            _httpClient = _applicationFactory.CreateClient();
            _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            _jsonOptions.Converters.Add(new JsonStringEnumConverter());
            _modelId = (await CatalogSeeder.SeedModelAsync(_applicationFactory, "Lenovo", "21JN0008HV", AssetType.Notebook)).Id;
        }
        [TestCleanup]
        public void Cleanup()
        {
            _applicationFactory?.Dispose();
            _httpClient?.Dispose();
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_201_Created()
        {

            // Headquarters store: the assigned user's asset becomes Used_In_HQ.
            var store = new StoreBuilder().WithStoreNumber("999").Build();
            var user = new ApplicationUserBuilder().WithStoreId(store.Id).Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456789",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);

            var responseBody = await response.Content.ReadFromJsonAsync<CreateAssetResponse>(_jsonOptions, CancellationToken.None);

            Assert.AreEqual(request.AssetName, responseBody!.AssetName);
            Assert.AreEqual(request.AssetType, responseBody.AssetType);
            Assert.AreEqual(request.AssetStatus, responseBody.AssetStatus);
            Assert.AreEqual("Lenovo", responseBody.Manufacturer);
            Assert.AreEqual("21JN0008HV", responseBody.Model);
            Assert.AreEqual(request.SerialNumber, responseBody.SerialNumber);
            Assert.AreEqual(request.MacAddress, responseBody.MacAddress);
            Assert.AreEqual(request.WifimacAddress, responseBody.WifimacAddress);
            Assert.AreEqual(request.Imei, responseBody.Imei);
            Assert.AreEqual(request.OperatingSystem, responseBody.OperatingSystem);
            Assert.AreEqual(request.OperatingSystemVersion, responseBody.OperatingSystemVersion);
            Assert.AreEqual(store.Id, responseBody.AssignedStoreId);
            Assert.AreEqual(user.Id, responseBody.AssignedUserId);
            Assert.AreEqual(request.AssignedVendorId, responseBody.AssignedVendorId);
            Assert.AreEqual(request.RfidTagId, responseBody.RfidTagId);
        }

        [TestMethod]
        public async Task CreateAsset_Should_Assign_Increasing_Inventory_Numbers_Starting_From_One()
        {
            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var inventoryNumbers = new List<int>();

            foreach (var serialNumber in new[] { "INV-API-001", "INV-API-002", "INV-API-003" })
            {
                var request = new CreateAssetRequest(
                    AssetName: $"Asset {serialNumber}",
                    AssetType: AssetType.Notebook,
                    AssetStatus: AssetStatus.In_HQ,
                    AssetModelId: _modelId,
                    SerialNumber: serialNumber,
                    MacAddress: null,
                    WifimacAddress: null,
                    Imei: null,
                    OperatingSystem: null,
                    OperatingSystemVersion: null,
                    AssignedEmployeeNumber: null,
                    AssignedStoreId: store.Id,
                    AssignedUserId: null,
                    AssignedVendorId: null,
                    RfidTagId: null,
                    WarrantyEndDate: null);

                using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

                Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);

                var responseBody = await response.Content.ReadFromJsonAsync<CreateAssetResponse>(_jsonOptions, CancellationToken.None);

                inventoryNumbers.Add(responseBody!.InventoryNumber);
            }

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, inventoryNumbers);
        }

        [TestMethod]
        public async Task CreateAsset_Should_Return_401_When_Request_Is_Not_Authenticaed()
        {
            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [TestMethod]
        public async Task CreateAsset_Should_Return_409_When_Serial_Number_Already_Exists()
        {
            // Headquarters store: the assigned user's asset becomes Used_In_HQ.
            var store = new StoreBuilder().WithStoreNumber("999").Build();
            var user = new ApplicationUserBuilder().WithStoreId(store.Id).Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var firstAsset = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );
            using var firstResponse = await _httpClient!.PostAsJsonAsync("/api/assets", firstAsset, CancellationToken.None);

            var secondAsset = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );
            using var secondResponse = await _httpClient!.PostAsJsonAsync("/api/assets", secondAsset, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Created, firstResponse.StatusCode);
            Assert.AreEqual(HttpStatusCode.Conflict, secondResponse.StatusCode);
        }

        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_Serial_Number_Is_Empty()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: string.Empty,
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_Asset_Name_Is_Empty()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: string.Empty,
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_Asset_Type_Is_Unknown()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Unknown,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_Asset_Status_Is_Unknown()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Unknown,
                AssetModelId: _modelId,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_AssetModelId_Is_Empty()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: Guid.Empty,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [TestMethod]
        public async Task CreateAsset_Should_Return_400_When_Model_Belongs_To_Another_Category()
        {

            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().Build();

            await SeedStore(store);
            await SeedUser(user);

            AddAuthenticatedHeaders(user);

            var request = new CreateAssetRequest(
                AssetName: "HUHQLAP0287",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.Used_In_HQ,
                AssetModelId: (await CatalogSeeder.SeedModelAsync(_applicationFactory, "Dell", "P2422H", AssetType.Monitor)).Id,
                SerialNumber: "PF4KVG84",
                MacAddress: "74:5D:22:3A:76:C7",
                WifimacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedEmployeeNumber: "103549",
                AssignedStoreId: store.Id,
                AssignedUserId: user.Id,
                AssignedVendorId: null,
                RfidTagId: "123456",
                WarrantyEndDate: null
                );

            using var response = await _httpClient!.PostAsJsonAsync("/api/assets", request, CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }


        private void AddAuthenticatedHeaders(ApplicationUser applicationUser)
        {
            ArgumentNullException.ThrowIfNull(applicationUser);

            _httpClient!.DefaultRequestHeaders.Add(TestAuthenticationHandler.AuthenticationHeader, "true");
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraObjectIdHeader, applicationUser.EntraObjectId.ToString());
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraTenantIdHeader, applicationUser.EntraTenantId.ToString());
        }

        private async Task SeedStore(Store store)
        {
            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await dbContext.Stores.AddAsync(store, CancellationToken.None);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }

        private async Task SeedUser(ApplicationUser user)
        {
            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await dbContext.ApplicationUsers.AddAsync(user, CancellationToken.None);
            await dbContext.SaveChangesAsync();
        }
    }
}
