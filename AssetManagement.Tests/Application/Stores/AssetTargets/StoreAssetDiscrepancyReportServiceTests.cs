using AssetManagement.Tests.Fakes;
using AssetManagement.Application.Common.Email;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Domain.Entities.Assets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Application.Stores.AssetTargets;

[TestClass]
public sealed class StoreAssetDiscrepancyReportServiceTests
{
    private StoreAssetTestDatabase _database = null!;
    private RecordingEmailSender _emailSender = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _database = await StoreAssetTestDatabase.CreateAsync();
        _emailSender = new RecordingEmailSender();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _database.DisposeAsync();
    }

    [TestMethod]
    public async Task SendAsync_Should_Report_Only_Non_Zero_Discrepancies_And_Skip_Excluded_Stores()
    {
        var budaors = await _database.AddStoreAsync("101", "Budaörs");
        var balanced = await _database.AddStoreAsync("102", "Kiegyensúlyozott");
        var headquarters = await _database.AddStoreAsync("999", "Központ");

        await _database.AddAssetsAsync(budaors.Id, AssetType.PDT, AssetStatus.In_Store, 3);
        await _database.AddAssetsAsync(budaors.Id, AssetType.PDT, AssetStatus.In_Service, 1);
        await _database.AddAssetsAsync(budaors.Id, AssetType.Notebook, AssetStatus.In_Store, 2);
        await _database.AddAssetsAsync(budaors.Id, AssetType.Monitor, AssetStatus.In_Store, 9);
        await _database.AddTargetAsync(budaors.Id, AssetType.PDT, 6);
        await _database.AddTargetAsync(budaors.Id, AssetType.Notebook, 2);

        await _database.AddAssetsAsync(balanced.Id, AssetType.PDT, AssetStatus.In_Store, 1);
        await _database.AddTargetAsync(balanced.Id, AssetType.PDT, 1);

        await _database.AddTargetAsync(headquarters.Id, AssetType.PDT, 10);

        var result = await CreateService().SendAsync(CancellationToken.None);

        Assert.IsTrue(result.EmailSent);
        Assert.AreEqual(1, result.StoreCount);
        Assert.AreEqual(1, result.DiscrepancyRowCount);

        var message = _emailSender.Messages.Single();
        CollectionAssert.AreEqual(new[] { "it@example.com" }, message.ToRecipients.ToArray());
        Assert.AreEqual("Eszközkezelő - Heti eltérés riport - 2026. 50. hét", message.Subject);
        StringAssert.Contains(message.HtmlBody, "101 - Buda&#246;rs");
        StringAssert.Contains(message.HtmlBody, "-2");
        StringAssert.Contains(message.TextBody, "101 - Budaörs");
        Assert.IsFalse(message.TextBody.Contains("Notebook"), "A zero discrepancy must not be reported.");
        Assert.IsFalse(message.TextBody.Contains("Monitor"), "A type without a target must not be reported.");
        Assert.IsFalse(message.TextBody.Contains("102 -"), "A store without discrepancy must not be reported.");
        Assert.IsFalse(message.TextBody.Contains("999 -"), "An excluded store must not be reported.");
        StringAssert.Contains(message.TextBody, "PDT | 3 | 1 | 4 | 6 | -2");
    }

    [TestMethod]
    public async Task SendAsync_Should_Report_Negative_Discrepancy()
    {
        var store = await _database.AddStoreAsync("101", "Budaörs");
        await _database.AddAssetsAsync(store.Id, AssetType.Notebook, AssetStatus.Used_In_Store, 7);
        await _database.AddTargetAsync(store.Id, AssetType.Notebook, 6);

        await CreateService().SendAsync(CancellationToken.None);

        StringAssert.Contains(_emailSender.Messages.Single().TextBody, "Notebook | 7 | 0 | 7 | 6 | +1");
    }

    [TestMethod]
    public async Task SendAsync_Should_Not_Send_Email_When_There_Is_No_Discrepancy()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddAssetsAsync(store.Id, AssetType.PDT, AssetStatus.In_Store, 2);
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 2);

        var result = await CreateService().SendAsync(CancellationToken.None);

        Assert.IsFalse(result.EmailSent);
        Assert.IsEmpty(_emailSender.Messages);
    }

    [TestMethod]
    public async Task SendAsync_Should_Use_Test_Recipient_In_Test_Mode()
    {
        var store = await _database.AddStoreAsync("101");
        await _database.AddTargetAsync(store.Id, AssetType.PDT, 1);

        await CreateService(testMode: true).SendAsync(CancellationToken.None);

        var message = _emailSender.Messages.Single();
        CollectionAssert.AreEqual(new[] { "test@example.com" }, message.ToRecipients.ToArray());
        StringAssert.StartsWith(message.Subject, "[TEST] ");
    }

    [TestMethod]
    public async Task SendAsync_Should_Throw_When_Report_Is_Disabled()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => CreateService(enabled: false).SendAsync(CancellationToken.None));
    }

    private StoreAssetDiscrepancyReportService CreateService(bool enabled = true, bool testMode = false)
    {
        var options = new TestOptionsMonitor<StoreAssetDiscrepancyReportOptions>(new StoreAssetDiscrepancyReportOptions
        {
            Enabled = enabled,
            CronExpression = "0 0 7 ? * MON",
            TimeZoneId = "Europe/Budapest",
            RecipientAddresses = ["it@example.com"],
            ExcludedStoreNumbers = ["999"],
            TestMode = testMode,
            TestRecipientAddress = "test@example.com"
        });

        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2026, 12, 7, 6, 0, 0, TimeSpan.Zero));

        return new StoreAssetDiscrepancyReportService(
            _database.StoreRepository,
            _database.TargetRepository,
            _emailSender,
            options,
            timeProvider,
            NullLogger<StoreAssetDiscrepancyReportService>.Instance);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}
