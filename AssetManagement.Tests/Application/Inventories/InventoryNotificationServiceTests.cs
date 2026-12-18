using AssetManagement.Tests.Fakes;
using AssetManagement.Application.Common.Email;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Inventories.Notifications;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Application.Inventories;

[TestClass]
public sealed class InventoryNotificationServiceTests
{
    private InventoryTestDatabase _database = null!;
    private RecordingEmailSender _emailSender = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _database = await InventoryTestDatabase.CreateAsync();
        _emailSender = new RecordingEmailSender();
        _database.UseItUser();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _database.DisposeAsync();
    }

    [TestMethod]
    public async Task NotifyStarted_Should_Send_To_The_Store_And_The_Central_Addresses()
    {
        var inventory = await StartAsync("101", new DateOnly(2026, 12, 20));

        await CreateService().NotifyStartedAsync(inventory, CancellationToken.None);

        var message = _emailSender.Messages.Single();
        CollectionAssert.AreEqual(
            new[] { "Prak_101_RT@praktiker.hu", "Prak_101_AT@praktiker.hu", "it@example.com" },
            message.ToRecipients.ToArray());
        Assert.AreEqual($"Eszközkezelő - IT leltár indult - Áruház 101 ({inventory.Code})", message.Subject);
        StringAssert.Contains(message.TextBody, "2026.12.20.");
        StringAssert.Contains(message.TextBody, "https://eszkoz.example.com/administration/inventories/" + inventory.Id);
    }

    [TestMethod]
    public async Task NotifyClosed_Should_List_The_Differences_Of_An_Approved_Inventory()
    {
        var store = await _database.AddStoreAsync("101", "Budaörs");
        var missing = await _database.AddAssetAsync(store.Id, AssetType.PDT, AssetStatus.In_Store);
        var started = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(store.Id, InventoryType.It, null, new DateOnly(2026, 12, 20), null));
        await _database.CountHandler().SubmitAsync(started.Id);
        await _database.ReviewHandler().ApproveAsync(started.Id);
        var inventory = (await _database.InventoryRepository.GetByIdAsync(started.Id))!;

        await CreateService().NotifyClosedAsync(inventory, CancellationToken.None);

        var message = _emailSender.Messages.Single();
        StringAssert.Contains(message.Subject, "IT leltár lezárva");
        StringAssert.Contains(message.TextBody, "Hiányzik | " + missing.AssetName);
        StringAssert.Contains(message.TextBody, missing.SerialNumber);
        // The e-mail also goes to the store, so it must not contain the inventory number.
        Assert.IsFalse(message.TextBody.Contains("Leltári szám"));
        Assert.IsFalse(message.HtmlBody.Contains("Leltári szám"));
    }

    [TestMethod]
    public async Task Notify_Should_Not_Send_When_Disabled_And_Should_Not_Throw_When_Sending_Fails()
    {
        var inventory = await StartAsync("101", new DateOnly(2026, 12, 20));

        await CreateService(enabled: false).NotifyStartedAsync(inventory, CancellationToken.None);
        Assert.AreEqual(0, _emailSender.Messages.Count);

        _emailSender.Fail = true;
        await CreateService().NotifyStartedAsync(inventory, CancellationToken.None);
    }

    [TestMethod]
    public async Task SendDueReminders_Should_Send_Once_Within_The_Reminder_Period()
    {
        var inventory = await StartAsync("101", new DateOnly(2026, 12, 20));

        _database.TimeProvider.UtcNow = new DateTimeOffset(2026, 12, 12, 6, 0, 0, TimeSpan.Zero);
        Assert.AreEqual(0, await CreateService().SendDueRemindersAsync(CancellationToken.None), "Eight days before is too early.");

        _database.TimeProvider.UtcNow = new DateTimeOffset(2026, 12, 13, 6, 0, 0, TimeSpan.Zero);
        Assert.AreEqual(1, await CreateService().SendDueRemindersAsync(CancellationToken.None));
        Assert.AreEqual(0, await CreateService().SendDueRemindersAsync(CancellationToken.None), "The reminder is sent only once.");

        var message = _emailSender.Messages.Single();
        StringAssert.Contains(message.Subject, "IT leltár emlékeztető");
        StringAssert.Contains(message.Subject, inventory.Code);
    }

    [TestMethod]
    public async Task SendDueReminders_Should_Skip_Inventories_Started_Within_The_Reminder_Period()
    {
        await StartAsync("101", new DateOnly(2026, 12, 10));

        _database.TimeProvider.UtcNow = new DateTimeOffset(2026, 12, 5, 6, 0, 0, TimeSpan.Zero);

        Assert.AreEqual(0, await CreateService().SendDueRemindersAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task SendDueReminders_Should_Skip_Submitted_Inventories()
    {
        var inventory = await StartAsync("101", new DateOnly(2026, 12, 20));
        await _database.CountHandler().SubmitAsync(inventory.Id);

        _database.TimeProvider.UtcNow = new DateTimeOffset(2026, 12, 15, 6, 0, 0, TimeSpan.Zero);

        Assert.AreEqual(0, await CreateService().SendDueRemindersAsync(CancellationToken.None));
    }

    private async Task<Inventory> StartAsync(string storeNumber, DateOnly dueDate)
    {
        var store = await _database.AddStoreAsync(storeNumber, "Budaörs");
        var response = await _database.StartHandler().HandleAsync(
            new CreateInventoryRequest(store.Id, InventoryType.It, null, dueDate, null));

        return (await _database.InventoryRepository.GetByIdAsync(response.Id))!;
    }

    private InventoryNotificationService CreateService(bool enabled = true) => new(
        _emailSender,
        _database.InventoryRepository,
        new TestOptionsMonitor<InventoryOptions>(new InventoryOptions
        {
            NotificationsEnabled = enabled,
            StoreRecipientAddressesTemplate = ["Prak_{0}_RT@praktiker.hu", "Prak_{0}_AT@praktiker.hu"],
            RecipientAddresses = ["it@example.com"],
            ApplicationUrl = "https://eszkoz.example.com/",
            ReminderDaysBeforeDueDate = 7
        }),
        _database.TimeProvider,
        NullLogger<InventoryNotificationService>.Instance);

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = [];

        public bool Fail { get; set; }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            if (Fail)
            {
                throw new InvalidOperationException("Graph is down.");
            }

            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}
