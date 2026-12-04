using AssetManagement.Application.Inventories;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using AssetManagement.Application.Common.Interfaces.CaseNumbers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.InventoryControllers
{
    [TestClass]
    public sealed class InventoryEndpointTests
    {
        private const string Endpoint = "/api/inventories";

        private AssetManagementWebApplicationFactory? _baseFactory;
        private WebApplicationFactory<Program>? _applicationFactory;
        private HttpClient? _httpClient;
        private JsonSerializerOptions _jsonOptions = null!;

        [TestInitialize]
        public void Initialize()
        {
            // The case number generator needs SQL Server row versions, so a simple sequence replaces it.
            _baseFactory = new AssetManagementWebApplicationFactory();
            _applicationFactory = _baseFactory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<ICaseNumberGenerator>();
                    services.AddSingleton<ICaseNumberGenerator, SequentialCaseNumberGenerator>();
                }));
            _httpClient = _applicationFactory.CreateClient();

            _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            _jsonOptions.Converters.Add(new JsonStringEnumConverter());
        }

        [TestCleanup]
        public void Cleanup()
        {
            _httpClient?.Dispose();
            _applicationFactory?.Dispose();
            _baseFactory?.Dispose();
        }

        [TestMethod]
        public async Task Inventory_Should_Go_From_Start_To_Approval()
        {
            var store = await SeedStoreAsync();
            var asset = await SeedAssetAsync(store.Id, "SN-1");
            await SeedAssetAsync(store.Id, "SN-2");
            await SeedUserAndAuthenticateAsync(new ApplicationUserBuilder().AsApplicationAdministrator().Build());

            using var storesResponse = await _httpClient!.GetAsync($"{Endpoint}/stores");
            Assert.AreEqual(HttpStatusCode.OK, storesResponse.StatusCode);
            var stores = await storesResponse.Content.ReadFromJsonAsync<List<JsonElement>>(_jsonOptions);
            Assert.IsTrue(stores!.Any(option => option.GetProperty("id").GetGuid() == store.Id));

            using var previewResponse = await _httpClient.GetAsync($"{Endpoint}/preview?storeId={store.Id}");
            Assert.AreEqual(HttpStatusCode.OK, previewResponse.StatusCode);
            var preview = await previewResponse.Content.ReadFromJsonAsync<InventoryPreviewResponse>(_jsonOptions);
            Assert.AreEqual(2, preview!.Rows.Single(row => row.AssetType == AssetType.PDT).ExpectedCount);

            using var startResponse = await _httpClient.PostAsJsonAsync(
                Endpoint,
                new { storeId = store.Id, type = "Store", assetTypes = new[] { "PDT" }, dueDate = "2099-12-31", note = "év végi" },
                _jsonOptions);
            Assert.AreEqual(HttpStatusCode.Created, startResponse.StatusCode);
            var started = await startResponse.Content.ReadFromJsonAsync<InventoryDetailsResponse>(_jsonOptions);
            Assert.AreEqual(2, started!.Counts.ExpectedCount);
            StringAssert.StartsWith(started.Code, "LT-");

            using var secondResponse = await _httpClient.PostAsJsonAsync(
                Endpoint,
                new { storeId = store.Id, type = "It", dueDate = "2099-12-31" },
                _jsonOptions);
            Assert.AreEqual(HttpStatusCode.Conflict, secondResponse.StatusCode);

            using var scanResponse = await _httpClient.PostAsJsonAsync(
                $"{Endpoint}/{started.Id}/scan",
                new { code = asset.InventoryNumber.ToString() },
                _jsonOptions);
            Assert.AreEqual(HttpStatusCode.OK, scanResponse.StatusCode);
            var scan = await scanResponse.Content.ReadFromJsonAsync<ScanInventoryItemResponse>(_jsonOptions);
            Assert.AreEqual(InventoryScanOutcome.Found, scan!.Outcome);
            Assert.AreEqual(asset.Id, scan.Item.AssetId);

            using var unknownResponse = await _httpClient.PostAsJsonAsync(
                $"{Endpoint}/{started.Id}/scan",
                new { code = "NINCS-ILYEN" },
                _jsonOptions);
            Assert.AreEqual(HttpStatusCode.NotFound, unknownResponse.StatusCode);

            using var submitResponse = await _httpClient.PostAsync($"{Endpoint}/{started.Id}/submit", null);
            Assert.AreEqual(HttpStatusCode.OK, submitResponse.StatusCode);
            var submitted = await submitResponse.Content.ReadFromJsonAsync<InventoryDetailsResponse>(_jsonOptions);
            Assert.AreEqual(InventoryStatus.Submitted, submitted!.Status);
            Assert.AreEqual(1, submitted.Counts.MissingCount);

            using var approveResponse = await _httpClient.PostAsync($"{Endpoint}/{started.Id}/approve", null);
            Assert.AreEqual(HttpStatusCode.OK, approveResponse.StatusCode);

            using var listResponse = await _httpClient.GetAsync($"{Endpoint}?status=Approved");
            var list = await listResponse.Content.ReadFromJsonAsync<GetInventoriesResponse>(_jsonOptions);
            Assert.AreEqual(started.Id, list!.Items.Single().Id);
            Assert.AreEqual(1, list.Items.Single().Counts.FoundCount);
        }

        [TestMethod]
        public async Task Start_Should_Return_403_For_A_Store_User()
        {
            var store = await SeedStoreAsync();
            await SeedUserAndAuthenticateAsync(new ApplicationUserBuilder().AsStoreAdministrator(store.Id).Build());

            using var response = await _httpClient!.PostAsJsonAsync(
                Endpoint,
                new { storeId = store.Id, type = "Store", assetTypes = new[] { "PDT" }, dueDate = "2099-12-31" },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [TestMethod]
        public async Task Start_Should_Return_400_For_A_Store_Inventory_Without_Category()
        {
            var store = await SeedStoreAsync();
            await SeedUserAndAuthenticateAsync(new ApplicationUserBuilder().AsApplicationAdministrator().Build());

            using var response = await _httpClient!.PostAsJsonAsync(
                Endpoint,
                new { storeId = store.Id, type = "Store", assetTypes = Array.Empty<string>(), dueDate = "2099-12-31" },
                _jsonOptions);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public async Task Store_User_Should_Count_And_Submit_The_Store_Inventory_Of_Its_Store()
        {
            var store = await SeedStoreAsync();
            var asset = await SeedAssetAsync(store.Id, "SN-1");
            await SeedUserAndAuthenticateAsync(new ApplicationUserBuilder().AsApplicationAdministrator().Build());

            using var startResponse = await _httpClient!.PostAsJsonAsync(
                Endpoint,
                new { storeId = store.Id, type = "Store", assetTypes = new[] { "PDT" }, dueDate = "2099-12-31" },
                _jsonOptions);
            var started = await startResponse.Content.ReadFromJsonAsync<InventoryDetailsResponse>(_jsonOptions);

            await SeedUserAndAuthenticateAsync(new ApplicationUserBuilder().AsStoreManagement(store.Id).Build());

            using var markResponse = await _httpClient.PutAsJsonAsync(
                $"{Endpoint}/{started!.Id}/items/{started.Items.Single().Id}",
                new { result = "Found" },
                _jsonOptions);
            Assert.AreEqual(HttpStatusCode.OK, markResponse.StatusCode);

            using var submitResponse = await _httpClient.PostAsync($"{Endpoint}/{started.Id}/submit", null);
            Assert.AreEqual(HttpStatusCode.OK, submitResponse.StatusCode);

            using var approveResponse = await _httpClient.PostAsync($"{Endpoint}/{started.Id}/approve", null);
            Assert.AreEqual(HttpStatusCode.Forbidden, approveResponse.StatusCode);
        }

        [TestMethod]
        public async Task GetList_Should_Return_401_When_Request_Is_Not_Authenticated()
        {
            using var response = await _httpClient!.GetAsync(Endpoint);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        private sealed class SequentialCaseNumberGenerator : ICaseNumberGenerator
        {
            private int _next;

            public Task<string> GenerateAsync(string prefix, DateTime occurredAtUtc, CancellationToken cancellationToken = default)
            {
                var next = Interlocked.Increment(ref _next);
                return Task.FromResult($"{prefix}-{occurredAtUtc.Year:D4}-{next:D6}");
            }
        }

        private async Task SeedUserAndAuthenticateAsync(ApplicationUser user)
        {
            using (var scope = _applicationFactory!.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await dbContext.ApplicationUsers.AddAsync(user);
                await dbContext.SaveChangesAsync();
            }

            _httpClient!.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.AuthenticationHeader, "true");
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraObjectIdHeader, user.EntraObjectId.ToString());
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraTenantIdHeader, user.EntraTenantId.ToString());
            _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.ApplicationRoleHeader, user.Role.ToString());
        }

        private async Task<Store> SeedStoreAsync()
        {
            var store = new StoreBuilder().WithStoreNumber("101").WithName("Budaörs").Build();

            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Stores.AddAsync(store);
            await dbContext.SaveChangesAsync();

            return store;
        }

        private async Task<Asset> SeedAssetAsync(Guid storeId, string serialNumber)
        {
            var asset = new AssetBuilder()
                .WithAssetType(AssetType.PDT)
                .WithAssetStatus(AssetStatus.In_Store)
                .WithAssignedStoreId(storeId)
                .WithSerialNumber(serialNumber)
                .WithAssetName(serialNumber)
                .WithoutRfidTag()
                .WithoutVendor()
                .WithoutAssignedUser()
                .WithAssignedEmployeeNumber(null)
                .Build();

            using var scope = _applicationFactory!.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Assets.AddAsync(asset);
            await dbContext.SaveChangesAsync();

            return asset;
        }
    }
}
