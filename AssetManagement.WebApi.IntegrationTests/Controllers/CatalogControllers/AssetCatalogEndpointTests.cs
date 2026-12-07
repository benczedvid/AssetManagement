using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.CatalogControllers;

[TestClass]
public sealed class AssetCatalogEndpointTests
{
    private const string Endpoint = "/api/catalog";

    private AssetManagementWebApplicationFactory? _factory;
    private HttpClient? _httpClient;
    private JsonSerializerOptions _jsonOptions = null!;

    [TestInitialize]
    public void Initialize()
    {
        _factory = new AssetManagementWebApplicationFactory();
        _httpClient = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        _jsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    [TestCleanup]
    public void Cleanup()
    {
        _httpClient?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    public async Task Manufacturers_For_Category_Should_List_Only_Selectable_Ones()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.CentralUser);
        await CatalogSeeder.SeedModelAsync(_factory!, "HP", "EliteBook 840 G10", AssetType.Notebook);
        await CatalogSeeder.SeedModelAsync(_factory!, "Dell", "P2422H", AssetType.Monitor);
        await CatalogSeeder.SeedModelAsync(_factory!, "Lenovo", "ThinkPad T14", AssetType.Notebook, isActive: false);

        var result = await _httpClient!.GetFromJsonAsync<List<ManufacturerSummary>>(
            $"{Endpoint}/manufacturers?assetType=Notebook", _jsonOptions);

        CollectionAssert.AreEqual(new[] { "HP" }, result!.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public async Task Models_Should_Filter_By_Category_And_Manufacturer()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.CentralUser);
        var g10 = await CatalogSeeder.SeedModelAsync(_factory!, "HP", "EliteBook 840 G10", AssetType.Notebook);
        await CatalogSeeder.SeedModelAsync(_factory!, "HP", "E24 G5", AssetType.Monitor);

        var result = await _httpClient!.GetFromJsonAsync<List<AssetModelSummary>>(
            $"{Endpoint}/models?assetType=Notebook&manufacturerId={g10.ManufacturerId}", _jsonOptions);

        CollectionAssert.AreEqual(new[] { "EliteBook 840 G10" }, result!.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public async Task Hotline_Agent_Cannot_Change_The_Catalog()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.HotlineAgent);

        using var response = await _httpClient!.PostAsJsonAsync($"{Endpoint}/manufacturers", new { name = "Zebra" });

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Administrator_Can_Create_Manufacturer_And_Model_And_Duplicate_Returns_409()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);

        using var manufacturerResponse = await _httpClient!.PostAsJsonAsync($"{Endpoint}/manufacturers", new { name = "Zebra" });
        Assert.AreEqual(HttpStatusCode.Created, manufacturerResponse.StatusCode);
        var manufacturer = await manufacturerResponse.Content.ReadFromJsonAsync<ManufacturerSummary>(_jsonOptions);

        using var modelResponse = await _httpClient.PostAsJsonAsync(
            $"{Endpoint}/models",
            new { manufacturerId = manufacturer!.Id, assetType = "PDT", name = "TC52" });
        Assert.AreEqual(HttpStatusCode.Created, modelResponse.StatusCode);

        using var duplicateResponse = await _httpClient.PostAsJsonAsync(
            $"{Endpoint}/models",
            new { manufacturerId = manufacturer.Id, assetType = "PDT", name = "tc52" });
        Assert.AreEqual(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    [TestMethod]
    public async Task Renaming_A_Model_Should_Update_The_Name_On_Its_Assets()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var model = await CatalogSeeder.SeedModelAsync(_factory!, "HP", "EliteBook 840 G1O", AssetType.Notebook);
        var store = new StoreBuilder().Build();
        var asset = new AssetBuilder().WithAssetType(AssetType.Notebook).WithAssignedStoreId(store.Id).WithoutAssignedUser().WithoutVendor().Build();

        using (var scope = _factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Stores.AddAsync(store);
            var trackedModel = await dbContext.AssetModels.Include(item => item.Manufacturer).SingleAsync(item => item.Id == model.Id);
            asset.ApplyModel(trackedModel);
            await dbContext.Assets.AddAsync(asset);
            await dbContext.SaveChangesAsync();
        }

        using var response = await _httpClient!.PutAsJsonAsync(
            $"{Endpoint}/models/{model.Id}",
            new { assetType = "Notebook", name = "EliteBook 840 G10" });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await verifyContext.Assets.AsNoTracking().SingleAsync(item => item.Id == asset.Id);
        Assert.AreEqual("EliteBook 840 G10", saved.Model);
        Assert.AreEqual("HP", saved.Manufacturer);
    }

    private async Task SeedUserAndAuthenticateAsync(ApplicationRole role)
    {
        var user = new ApplicationUserBuilder().WithRole(role).Build();

        using (var scope = _factory!.Services.CreateScope())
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
}
