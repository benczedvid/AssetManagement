using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Runtime;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Tests.Builders;
using AssetManagement.WebApi.IntegrationTests.Authentication;
using AssetManagement.WebApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.WebApi.IntegrationTests.Controllers.SettingsControllers;

[TestClass]
public sealed class SettingsEndpointTests
{
    private const string Endpoint = "/api/settings";
    private const string OverdueSection = "OverdueAssetReport";

    private AssetManagementWebApplicationFactory? _factory;
    private HttpClient? _httpClient;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    [TestInitialize]
    public void Initialize()
    {
        _factory = new AssetManagementWebApplicationFactory();
        _httpClient = _factory.CreateClient();
    }

    [TestCleanup]
    public void Cleanup()
    {
        _httpClient?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    public async Task Sections_Should_List_Only_The_Allow_Listed_Sections()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);

        var sections = await _httpClient!.GetFromJsonAsync<List<JsonElement>>($"{Endpoint}/sections", _jsonOptions);

        CollectionAssert.AreEquivalent(
            new[] { "StartOfDayAssetReport", "EndOfDayAssetReport", "OverdueAssetReport", "StoreAssetDiscrepancyReport", "Inventories", "EntraUserSynchronization", "Mdm:Synchronization" },
            sections!.Select(section => section.GetProperty("name").GetString()).ToArray());
    }

    [TestMethod]
    public async Task Section_Should_Return_Values_From_Configuration_Without_Secrets()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);

        var section = await _httpClient!.GetFromJsonAsync<JsonElement>($"{Endpoint}/sections/{OverdueSection}", _jsonOptions);
        var fields = section.GetProperty("fields").EnumerateArray().ToArray();

        Assert.IsFalse(fields.Any(field => field.GetProperty("key").GetString()!.Contains("Secret", StringComparison.OrdinalIgnoreCase)));

        var schedule = fields.Single(field => field.GetProperty("key").GetString() == "OverdueAssetReport:CronExpression").GetProperty("value");
        Assert.AreEqual("12:00", schedule.GetProperty("time").GetString());
        Assert.AreEqual(7, schedule.GetProperty("days").GetArrayLength());
        Assert.AreEqual("Naponta 12:00", section.GetProperty("scheduleDescription").GetString());
    }

    [TestMethod]
    public async Task Hotline_Agent_Can_View_But_Cannot_Change_Settings()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.HotlineAgent);

        using var getResponse = await _httpClient!.GetAsync($"{Endpoint}/sections/{OverdueSection}");
        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);

        using var putResponse = await _httpClient.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new { version = "x", values = new Dictionary<string, object>() },
            _jsonOptions);
        Assert.AreEqual(HttpStatusCode.Forbidden, putResponse.StatusCode);

        using var runResponse = await _httpClient.PostAsync($"{Endpoint}/sections/{OverdueSection}/run", null);
        Assert.AreEqual(HttpStatusCode.Forbidden, runResponse.StatusCode);
    }

    [TestMethod]
    public async Task Central_User_Cannot_View_Settings()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.CentralUser);

        using var response = await _httpClient!.GetAsync($"{Endpoint}/sections");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Update_Should_Store_The_Values_Log_The_Changes_And_Apply_Them_Immediately()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var version = await GetVersionAsync(OverdueSection);

        using var response = await _httpClient!.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new
            {
                version,
                values = new Dictionary<string, object?>
                {
                    ["OverdueAssetReport:CronExpression"] = new { time = "06:30", days = new[] { "MON", "FRI" } },
                    ["OverdueAssetReport:RecipientAddresses"] = new[] { "it@praktiker.hu" },
                    ["OverdueAssetReport:Subject"] = "Új tárgy",
                },
            },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        var section = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        Assert.AreEqual("hétfő, péntek 06:30", section.GetProperty("scheduleDescription").GetString()!.ToLowerInvariant());
        Assert.IsTrue(section.GetProperty("nextRunAtUtc").ValueKind != JsonValueKind.Null);

        var options = _factory!.Services.GetRequiredService<IOptionsMonitor<OverdueAssetReportOptions>>().CurrentValue;
        Assert.AreEqual("0 30 6 ? * MON,FRI", options.CronExpression);
        CollectionAssert.AreEqual(new[] { "it@praktiker.hu" }, options.RecipientAddresses);
        Assert.AreEqual("Új tárgy", options.Subject);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.AreEqual(3, await dbContext.ApplicationSettings.CountAsync());
            Assert.AreEqual(3, await dbContext.ApplicationSettingChanges.CountAsync());
        }

        var changes = await _httpClient.GetFromJsonAsync<JsonElement>($"{Endpoint}/changes?section={OverdueSection}", _jsonOptions);
        Assert.AreEqual(3, changes.GetProperty("totalCount").GetInt32());
        var scheduleChange = changes.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("key").GetString() == "OverdueAssetReport:CronExpression");
        Assert.AreEqual("Naponta 12:00", scheduleChange.GetProperty("oldValue").GetString());
    }

    [TestMethod]
    public async Task Update_Should_Return_409_When_The_Settings_Changed_Meanwhile()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);

        using var response = await _httpClient!.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new { version = "OUTDATED", values = new Dictionary<string, object> { ["OverdueAssetReport:Subject"] = "X" } },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task Update_Should_Return_400_With_Field_Errors_For_Invalid_Values()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var version = await GetVersionAsync(OverdueSection);

        using var response = await _httpClient!.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new
            {
                version,
                values = new Dictionary<string, object?>
                {
                    ["OverdueAssetReport:RecipientAddresses"] = Array.Empty<string>(),
                    ["OverdueAssetReport:TestMode"] = false,
                },
            },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        Assert.IsTrue(problem.GetProperty("errors").TryGetProperty("OverdueAssetReport:RecipientAddresses", out _));

        using var invalidEmailResponse = await _httpClient.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new { version, values = new Dictionary<string, object?> { ["OverdueAssetReport:RecipientAddresses"] = new[] { "nem-email" } } },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.BadRequest, invalidEmailResponse.StatusCode);
    }

    [TestMethod]
    public async Task Update_Should_Reject_Settings_Outside_The_Allow_List()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var version = await GetVersionAsync(OverdueSection);

        using var response = await _httpClient!.PutAsJsonAsync(
            $"{Endpoint}/sections/{OverdueSection}",
            new { version, values = new Dictionary<string, object?> { ["AzureAd:ClientId"] = "hack" } },
            _jsonOptions);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

        using var unknownSectionResponse = await _httpClient.GetAsync($"{Endpoint}/sections/AzureAd");
        Assert.AreEqual(HttpStatusCode.NotFound, unknownSectionResponse.StatusCode);
    }

    [TestMethod]
    public async Task Run_Should_Start_A_Scheduled_Job_And_Reject_Sections_Without_A_Job()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);

        using var response = await _httpClient!.PostAsync($"{Endpoint}/sections/{OverdueSection}/run", null);
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);

        using var noJobResponse = await _httpClient.PostAsync($"{Endpoint}/sections/EntraUserSynchronization/run", null);
        Assert.AreEqual(HttpStatusCode.BadRequest, noJobResponse.StatusCode);
    }

    [TestMethod]
    public async Task Initializer_Should_Copy_The_Configuration_Values_Once_And_Keep_Them()
    {
        await SeedUserAndAuthenticateAsync(ApplicationRole.ApplicationAdministrator);
        var versionBefore = await GetVersionAsync(OverdueSection);
        var expectedCount = ApplicationSettingDefinitions.Sections.Sum(section => section.Fields.Count);

        for (var run = 0; run < 2; run++)
        {
            using var scope = _factory!.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationSettingsInitializer>().InitializeAsync(CancellationToken.None);
        }

        using (var scope = _factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.AreEqual(expectedCount, await dbContext.ApplicationSettings.CountAsync());
            Assert.AreEqual(0, await dbContext.ApplicationSettingChanges.CountAsync());
        }

        Assert.AreEqual(versionBefore, await GetVersionAsync(OverdueSection));
        Assert.IsTrue(_factory.Services.GetRequiredService<ApplicationSettingsCache>().IsLoaded);
    }

    private async Task<string> GetVersionAsync(string sectionName)
    {
        var section = await _httpClient!.GetFromJsonAsync<JsonElement>($"{Endpoint}/sections/{sectionName}", _jsonOptions);

        return section.GetProperty("version").GetString()!;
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
