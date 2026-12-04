using AssetManagement.Application.Stores.AssetTargets;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.ValueObjects.Address;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.StoreControllers
{
    [TestClass]
    public sealed class StoreAssetTargetEndpointTests
    {
        private const string Endpoint = "/api/stores";

        private AssetManagementWebApplicationFactory? _applicationFactory;
        private HttpClient? _httpClient;
        private JsonSerializerOptions _jsonOptions = null!;

        [TestInitialize]
        public void Initialize()
        {
            _applicationFactory = new AssetManagementWebApplicationFactory();
            _httpClient = _applicationFactory.CreateClient();

            _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            _jsonOptions.Converters.Add(new JsonStringEnumConverter());
        }

        [TestCleanup]
        public void Cleanup()
        {
            _httpClient?.Dispose();
            _applicationFactory?.Dispose();
        }

        [TestMethod]
        public async Task GetAssetSummary_Should_Return_Counts_And_Discrepancy()
        {
            AddAuthenticatedHeaders();
            var store = await SeedStoreAsync();
            await SeedAssetAsync(store.Id, AssetStatus.In_Store, "SN-1");
            await SeedAssetAsync(store.Id, AssetStatus.In_Service, "SN-2");
            await SeedAssetAsync(store.Id, AssetStatus.Disposed, "SN-3");

            using var putResponse = await _httpClient!.PutAsJsonAsync(
                $"{Endpoint}/{store.Id}/asset-targets",
                new { targets = new[] { new { assetType = "PDT", targetCount = 5 } } },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.OK, putResponse.StatusCode);

            using var response = await _httpClient.GetAsync($"{Endpoint}/{store.Id}/asset-summary");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            var summary = await response.Content.ReadFromJsonAsync<StoreAssetSummaryResponse>(_jsonOptions);

            Assert.IsNotNull(summary);
            var row = summary.Rows.Single();
            Assert.AreEqual(AssetType.PDT, row.AssetType);
            Assert.AreEqual(1, row.ActiveCount);
            Assert.AreEqual(1, row.InactiveCount);
            Assert.AreEqual(2, row.TotalCount);
            Assert.AreEqual(5, row.TargetCount);
            Assert.AreEqual(-3, row.Discrepancy);
        }

        [TestMethod]
        public async Task SetAssetTargets_Should_Allow_Hotline_Agent()
        {
            AddAuthenticatedHeaders("HotlineAgent");
            var store = await SeedStoreAsync();

            using var response = await _httpClient!.PutAsJsonAsync(
                $"{Endpoint}/{store.Id}/asset-targets",
                new { targets = new[] { new { assetType = "Printer", targetCount = 0 } } },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        [TestMethod]
        public async Task SetAssetTargets_Should_Return_400_For_Unknown_Asset_Type()
        {
            AddAuthenticatedHeaders();
            var store = await SeedStoreAsync();

            using var response = await _httpClient!.PutAsJsonAsync(
                $"{Endpoint}/{store.Id}/asset-targets",
                new { targets = new[] { new { assetType = "Unknown", targetCount = 1 } } },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public async Task SetAssetTargets_Should_Return_400_For_Negative_Target()
        {
            AddAuthenticatedHeaders();
            var store = await SeedStoreAsync();

            using var response = await _httpClient!.PutAsJsonAsync(
                $"{Endpoint}/{store.Id}/asset-targets",
                new { targets = new[] { new { assetType = "PDT", targetCount = -1 } } },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public async Task GetAssetSummary_Should_Return_404_When_Store_Does_Not_Exist()
        {
            AddAuthenticatedHeaders();

            using var response = await _httpClient!.GetAsync($"{Endpoint}/{Guid.NewGuid()}/asset-summary");

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }

        [TestMethod]
        public async Task GetAssetSummary_Should_Return_403_For_Store_User()
        {
            AddAuthenticatedHeaders("StoreAdministrator");
            var store = await SeedStoreAsync();

            using var response = await _httpClient!.GetAsync($"{Endpoint}/{store.Id}/asset-summary");

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [TestMethod]
        public async Task GetAssetSummary_Should_Return_401_When_Request_Is_Not_Authenticated()
        {
            using var response = await _httpClient!.GetAsync($"{Endpoint}/{Guid.NewGuid()}/asset-summary");

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        private void AddAuthenticatedHeaders(string? role = null)
        {
            _httpClient!.DefaultRequestHeaders.Add(TestAuthenticationHandler.AuthenticationHeader, "true");
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraObjectIdHeader, Guid.NewGuid().ToString());
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraTenantIdHeader, Guid.NewGuid().ToString());

            if (role is not null)
            {
                _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.ApplicationRoleHeader, role);
            }
        }

        private async Task<Store> SeedStoreAsync()
        {
            var store = Store.Create("101", "Budaörs", CountryCodes.HUN, "2040", "Budaörs", "Példa", PublicSpaces.Street, "1");

            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Stores.AddAsync(store);
            await dbContext.SaveChangesAsync();

            return store;
        }

        private async Task SeedAssetAsync(Guid storeId, AssetStatus status, string serialNumber)
        {
            var asset = new AssetBuilder()
                .WithAssetType(AssetType.PDT)
                .WithAssetStatus(status)
                .WithAssignedStoreId(storeId)
                .WithSerialNumber(serialNumber)
                .WithAssetName(serialNumber)
                .WithoutRfidTag()
                .WithoutVendor()
                .WithoutAssignedUser()
                .WithMacAddress(null)
                .WithWiFiMacAddress(null)
                .WithImei(null)
                .Build();

            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Assets.AddAsync(asset);
            await dbContext.SaveChangesAsync();
        }
    }
}
