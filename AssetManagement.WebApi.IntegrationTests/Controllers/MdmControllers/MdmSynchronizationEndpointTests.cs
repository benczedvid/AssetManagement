using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.MdmControllers;

[TestClass]
public sealed class MdmSynchronizationEndpointTests
{
    private const string Endpoint = "/api/mdm/synchronization";
    private const string SettingsSection = "Mdm:Synchronization";

    private readonly FakeMdmProvider _mdmProvider = new() { Name = "Intune" };
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private AssetManagementWebApplicationFactory? _factory;
    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>? _application;
    private HttpClient? _httpClient;

    [TestInitialize]
    public void Initialize()
    {
        _factory = new AssetManagementWebApplicationFactory();
        _application = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMdmProvider>();
            services.AddSingleton<IMdmProvider>(_mdmProvider);
        }));
        _httpClient = _application.CreateClient();
    }

    [TestCleanup]
    public void Cleanup()
    {
        _httpClient?.Dispose();
        _application?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    public async Task Status_Should_Be_Empty_Before_The_First_Synchronization()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.HotlineAgent);

        var status = await _httpClient!.GetFromJsonAsync<JsonElement>(Endpoint, _jsonOptions);

        Assert.AreEqual("Intune", status.GetProperty("provider").GetString());
        Assert.IsTrue(status.GetProperty("integrationEnabled").GetBoolean());
        Assert.AreEqual(1440, status.GetProperty("intervalMinutes").GetInt32());
        Assert.AreEqual(JsonValueKind.Null, status.GetProperty("lastRunAtUtc").ValueKind);
    }

    [TestMethod]
    public async Task Run_Should_Synchronize_Now_And_Store_The_Last_Sync_Time()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        _mdmProvider.WithDevice(new MdmDevice("d1", "PDT-1", "SN-1", "Android", MdmRingAvailability.Available, "14", null, null));

        using var response = await _httpClient!.PostAsync($"{Endpoint}/run", null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        var status = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        Assert.IsTrue(status.GetProperty("lastRunSucceeded").GetBoolean());
        Assert.AreEqual(1, status.GetProperty("deviceCount").GetInt32());

        // The time is sent with an explicit UTC offset, so the browser can show it in local time.
        var lastRun = status.GetProperty("lastRunAtUtc").GetString()!;
        StringAssert.EndsWith(lastRun, "+00:00");

        var reloaded = await _httpClient.GetFromJsonAsync<JsonElement>(Endpoint, _jsonOptions);
        Assert.AreEqual(
            status.GetProperty("lastRunAtUtc").GetDateTimeOffset(),
            reloaded.GetProperty("lastRunAtUtc").GetDateTimeOffset());

        using var scope = _application!.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var state = await dbContext.MdmSynchronizationStates.SingleAsync();
        Assert.AreEqual("Intune", state.Provider);
        Assert.IsNotNull(state.LastRunStartedBy);
    }

    [TestMethod]
    public async Task Run_Should_Return_The_Mdm_Error_In_The_Status()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        _mdmProvider.GetAllException = new MdmProviderException("forbidden", 403);

        using var response = await _httpClient!.PostAsync($"{Endpoint}/run", null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var status = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        Assert.IsFalse(status.GetProperty("lastRunSucceeded").GetBoolean());
        StringAssert.Contains(status.GetProperty("lastErrorMessage").GetString(), "HTTP 403");
    }

    [TestMethod]
    public async Task Run_Should_Return_409_While_Another_Run_Is_In_Progress()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        using var running = _application!.Services.GetRequiredService<MdmSynchronizationLock>().TryAcquire();

        using var response = await _httpClient!.PostAsync($"{Endpoint}/run", null);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task Hotline_Agent_Can_View_But_Cannot_Run()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.HotlineAgent);

        using var response = await _httpClient!.PostAsync($"{Endpoint}/run", null);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Central_User_Cannot_View_The_Status()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.CentralUser);

        using var response = await _httpClient!.GetAsync(Endpoint);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Synchronization_Settings_Should_Be_Editable_Through_The_Settings_Api()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var sectionUrl = $"/api/settings/sections/{Uri.EscapeDataString(SettingsSection)}";

        var section = await _httpClient!.GetFromJsonAsync<JsonElement>(sectionUrl, _jsonOptions);
        Assert.AreEqual("MdmSynchronization", section.GetProperty("kind").GetString());

        using var response = await _httpClient.PutAsJsonAsync(
            sectionUrl,
            new
            {
                version = section.GetProperty("version").GetString(),
                values = new Dictionary<string, object?>
                {
                    ["Mdm:Synchronization:Enabled"] = false,
                    ["Mdm:Synchronization:Interval"] = 720,
                },
            },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

        var options = _application!.Services.GetRequiredService<IOptionsMonitor<SynchronizeMdmDevicesOptions>>().CurrentValue;
        Assert.IsFalse(options.Enabled);
        Assert.AreEqual(TimeSpan.FromHours(12), options.Interval);

        var status = await _httpClient.GetFromJsonAsync<JsonElement>(Endpoint, _jsonOptions);
        Assert.IsFalse(status.GetProperty("scheduledSynchronizationEnabled").GetBoolean());
        Assert.AreEqual(720, status.GetProperty("intervalMinutes").GetInt32());
    }

    private async Task SeedUserAndAuthenticateAsync(ApplicationRole role)
    {
        var user = new ApplicationUserBuilder().WithRole(role).Build();

        using (var scope = _application!.Services.CreateScope())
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
