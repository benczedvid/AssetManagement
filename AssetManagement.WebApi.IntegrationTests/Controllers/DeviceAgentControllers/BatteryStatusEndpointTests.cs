using AssetManagement.Application.DeviceTelemetry.GetAssetBattery;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.Authentication;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.DeviceAgentControllers;

[TestClass]
public sealed class BatteryStatusEndpointTests
{
    private const string ReportEndpoint = "/api/device-agent/battery-status";
    private const string SerialNumber = "21123522500123";

    private AssetManagementWebApplicationFactory _applicationFactory = null!;
    private HttpClient _httpClient = null!;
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
    public async Task Report_Should_Return_401_Without_Api_Key()
    {
        await SeedAssetAsync();

        using var response = await _httpClient.PostAsJsonAsync(ReportEndpoint, ZebraReport(), _jsonOptions);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Report_Should_Return_401_With_Wrong_Api_Key()
    {
        await SeedAssetAsync();

        using var request = CreateReportRequest(ZebraReport(), "wrong-key");
        using var response = await _httpClient.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Report_Should_Not_Accept_A_User_Token()
    {
        await SeedAssetAsync();
        _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.AuthenticationHeader, "true");

        using var response = await _httpClient.PostAsJsonAsync(ReportEndpoint, ZebraReport(), _jsonOptions);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Report_Should_Store_The_Reading()
    {
        var asset = await SeedAssetAsync();

        using var request = CreateReportRequest(ZebraReport(), AssetManagementWebApplicationFactory.DeviceApiKey);
        using var response = await _httpClient.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);

        using var scope = _applicationFactory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reading = await dbContext.AssetBatteryReadings.SingleAsync();

        Assert.AreEqual(asset.Id, reading.AssetId);
        Assert.AreEqual(87, reading.HealthPercent);
        Assert.AreEqual(BatteryChargingState.Charging, reading.ChargingState);
        Assert.AreEqual(BatteryCycleCountSource.Estimated, reading.CycleCountSource);
        Assert.AreEqual(120, reading.CycleCount);
    }

    [TestMethod]
    public async Task Report_Should_Return_404_For_Unknown_Serial_Number()
    {
        await SeedAssetAsync();

        using var request = CreateReportRequest(
            ZebraReport() with { SerialNumber = "UNKNOWN" },
            AssetManagementWebApplicationFactory.DeviceApiKey);
        using var response = await _httpClient.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Report_Should_Return_400_For_Out_Of_Range_Value()
    {
        await SeedAssetAsync();

        using var request = CreateReportRequest(
            ZebraReport() with { LevelPercent = 140 },
            AssetManagementWebApplicationFactory.DeviceApiKey);
        using var response = await _httpClient.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task GetBattery_Should_Return_The_Reported_Data_To_A_Central_User()
    {
        var asset = await SeedAssetAsync();
        await SeedUserAsync(new ApplicationUserBuilder().AsCentralUser().Build(), ApplicationRole.CentralUser);

        using (var request = CreateReportRequest(ZebraReport(), AssetManagementWebApplicationFactory.DeviceApiKey))
        using (var reportResponse = await _httpClient.SendAsync(request))
        {
            Assert.AreEqual(HttpStatusCode.Created, reportResponse.StatusCode);
        }

        using var response = await _httpClient.GetAsync($"/api/assets/{asset.Id}/battery?days=30");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<GetAssetBatteryResponse>(_jsonOptions);

        Assert.IsNotNull(body);
        Assert.IsNotNull(body.Latest);
        Assert.AreEqual(87, body.Latest.HealthPercent);
        Assert.HasCount(1, body.Days);
        Assert.AreEqual(55, body.Days[0].MinimumLevelPercent);
    }

    [TestMethod]
    public async Task GetBattery_Should_Return_403_To_A_Store_User()
    {
        var asset = await SeedAssetAsync();
        await SeedUserAsync(new ApplicationUserBuilder().AsStoreManagement(asset.AssignedStoreId).Build(), ApplicationRole.StoreManagement);

        using var response = await _httpClient.GetAsync($"/api/assets/{asset.Id}/battery");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task GetBattery_Should_Return_400_For_Invalid_Days()
    {
        var asset = await SeedAssetAsync();
        await SeedUserAsync(new ApplicationUserBuilder().AsApplicationAdministrator().Build(), ApplicationRole.ApplicationAdministrator);

        using var response = await _httpClient.GetAsync($"/api/assets/{asset.Id}/battery?days=0");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static ReportBody ZebraReport() => new(
        SerialNumber,
        DateTimeOffset.UtcNow.AddMinutes(-1),
        LevelPercent: 55,
        ChargingState: "Charging",
        PowerSource: "Ac",
        Health: "Good",
        TemperatureCelsius: 31.4m,
        HealthPercent: 87,
        RatedCapacityMah: 4150,
        TotalCumulativeChargeMah: 498000,
        DecommissionStatus: "Good",
        DeviceManufacturer: "Zebra Technologies",
        DeviceModel: "TC57");

    private HttpRequestMessage CreateReportRequest(ReportBody body, string apiKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, ReportEndpoint)
        {
            Content = JsonContent.Create(body, options: _jsonOptions)
        };

        request.Headers.Add(DeviceApiKeyAuthenticationHandler.HeaderName, apiKey);

        return request;
    }

    private async Task<Asset> SeedAssetAsync()
    {
        var store = new StoreBuilder().Build();
        var asset = new AssetBuilder().WithAssignedStoreId(store.Id).WithoutAssignedUser().WithSerialNumber(SerialNumber).Build();

        using var scope = _applicationFactory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Stores.AddAsync(store);
        await dbContext.Assets.AddAsync(asset);
        await dbContext.SaveChangesAsync();

        return asset;
    }

    private async Task SeedUserAsync(ApplicationUser user, ApplicationRole role)
    {
        using (var scope = _applicationFactory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await dbContext.ApplicationUsers.AddAsync(user);
            await dbContext.SaveChangesAsync();
        }

        _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.AuthenticationHeader, "true");
        _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraObjectIdHeader, user.EntraObjectId.ToString());
        _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.EntraTenantIdHeader, user.EntraTenantId.ToString());
        _httpClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.ApplicationRoleHeader, role.ToString());
    }

    private sealed record ReportBody(
        string SerialNumber,
        DateTimeOffset? RecordedAt,
        int? LevelPercent = null,
        string? ChargingState = null,
        string? PowerSource = null,
        string? Health = null,
        decimal? TemperatureCelsius = null,
        int? HealthPercent = null,
        int? RatedCapacityMah = null,
        int? TotalCumulativeChargeMah = null,
        string? DecommissionStatus = null,
        string? DeviceManufacturer = null,
        string? DeviceModel = null);
}
