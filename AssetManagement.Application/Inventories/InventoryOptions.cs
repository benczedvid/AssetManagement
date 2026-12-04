namespace AssetManagement.Application.Inventories;

/// <summary>
/// Settings of the inventory module and its e-mail notifications.
/// </summary>
public sealed class InventoryOptions
{
    public const string SectionName = "Inventories";

    /// <summary>
    /// The time zone that decides what "today" is for due dates and reminders.
    /// </summary>
    public string TimeZoneId { get; init; } = "Europe/Budapest";

    /// <summary>
    /// When false, no inventory e-mail is sent.
    /// </summary>
    public bool NotificationsEnabled { get; init; }

    /// <summary>
    /// When the reminder job runs, e.g. every day at 7:00.
    /// </summary>
    public string ReminderCronExpression { get; init; } = "0 0 7 ? * *";

    /// <summary>
    /// How many days before the due date the reminder is sent.
    /// </summary>
    public int ReminderDaysBeforeDueDate { get; init; } = 7;

    /// <summary>
    /// The addresses of the store, where {0} is the store number, e.g. Prak_{0}_RT@praktiker.hu.
    /// </summary>
    public string[] StoreRecipientAddressesTemplate { get; init; } = [];

    /// <summary>
    /// Addresses that receive every inventory e-mail, e.g. the central IT list.
    /// </summary>
    public string[] RecipientAddresses { get; init; } = [];

    /// <summary>
    /// The base address of the client application, used for links in the e-mails. Optional.
    /// </summary>
    public string? ApplicationUrl { get; init; }

    public bool TestMode { get; init; }

    public string? TestRecipientAddress { get; init; }
}
