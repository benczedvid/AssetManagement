using System.Globalization;
using System.Net;
using System.Text;
using AssetManagement.Application.Common.Email;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Inventories.Notifications;

public interface IInventoryNotificationService
{
    /// <summary>
    /// Sends the e-mail about a started inventory. Never throws: a failure is logged.
    /// </summary>
    Task NotifyStartedAsync(Inventory inventory, CancellationToken cancellationToken);

    /// <summary>
    /// Sends the e-mail about an approved or cancelled inventory. Never throws: a failure is logged.
    /// </summary>
    Task NotifyClosedAsync(Inventory inventory, CancellationToken cancellationToken);

    /// <summary>
    /// Sends the reminders of the inventories in progress whose due date is near.
    /// </summary>
    /// <returns>The number of reminders sent.</returns>
    Task<int> SendDueRemindersAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Sends the inventory e-mails: when an inventory starts, before its due date, and when it closes.
/// </summary>
/// <remarks>
/// Every e-mail goes to the store's mailboxes (StoreRecipientAddressesTemplate with the
/// store number) and to the central addresses (RecipientAddresses).
/// </remarks>
public sealed class InventoryNotificationService : IInventoryNotificationService
{
    private readonly IEmailSender _emailSender;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly InventoryOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InventoryNotificationService> _logger;

    public InventoryNotificationService(
        IEmailSender emailSender,
        IInventoryRepository inventoryRepository,
        IOptionsMonitor<InventoryOptions> options,
        TimeProvider timeProvider,
        ILogger<InventoryNotificationService> logger)
    {
        ArgumentNullException.ThrowIfNull(emailSender);
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _emailSender = emailSender;
        _inventoryRepository = inventoryRepository;
        _options = options.CurrentValue;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task NotifyStartedAsync(Inventory inventory, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        return SendSafelyAsync(
            inventory,
            "started",
            () => CreateMessage(
                inventory,
                $"{TypeLabel(inventory.Type)} indult",
                $"{TypeLabel(inventory.Type)} indult",
                "Elindult az alábbi leltár. A leltározást a határidőig kérjük befejezni.",
                includeResults: false),
            cancellationToken);
    }

    public Task NotifyClosedAsync(Inventory inventory, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        var (title, lead) = inventory.Status == InventoryStatus.Approved
            ? ($"{TypeLabel(inventory.Type)} lezárva", "Az IT jóváhagyta a leltár eredményét. Az eltérések listája lent látható.")
            : ($"{TypeLabel(inventory.Type)} visszavonva", "Az IT visszavonta a leltárt, eredménye nem érvényes.");

        return SendSafelyAsync(
            inventory,
            "closed",
            () => CreateMessage(inventory, title, title, lead, includeResults: inventory.Status == InventoryStatus.Approved),
            cancellationToken);
    }

    public async Task<int> SendDueRemindersAsync(CancellationToken cancellationToken)
    {
        if (!_options.NotificationsEnabled)
        {
            _logger.LogInformation("Inventory notifications are disabled; no reminder was sent.");
            return 0;
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = InventoryClock.Today(nowUtc, _options.TimeZoneId);
        var days = Math.Max(0, _options.ReminderDaysBeforeDueDate);

        var candidates = await _inventoryRepository.GetInProgressDueBetweenForUpdateAsync(
            today,
            today.AddDays(days),
            cancellationToken);

        var sent = 0;

        foreach (var inventory in candidates)
        {
            if (inventory.ReminderSentAtUtc is not null)
            {
                continue;
            }

            // When the due date was already within the reminder period at the start,
            // the start e-mail is enough.
            var startedOn = InventoryClock.ToLocalDate(inventory.CreatedAtUtc, _options.TimeZoneId);

            if (inventory.DueDate.DayNumber - startedOn.DayNumber <= days)
            {
                continue;
            }

            var counts = InventoryDetailsBuilder.CountItems(inventory);
            var lead = $"A leltár határideje {FormatDate(inventory.DueDate)}. " +
                $"Eddig {counts.ExpectedCount - counts.PendingCount} / {counts.ExpectedCount} tétel ellenőrizve.";

            var message = CreateMessage(
                inventory,
                $"{TypeLabel(inventory.Type)} emlékeztető",
                $"Emlékeztető: {TypeLabel(inventory.Type)}",
                lead,
                includeResults: false);

            try
            {
                await _emailSender.SendAsync(message, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "The inventory reminder could not be sent. InventoryId: {InventoryId}", inventory.Id);
                continue;
            }

            inventory.MarkReminderSent(nowUtc);
            await _inventoryRepository.SaveChangesAsync(cancellationToken);
            sent++;

            _logger.LogInformation("The inventory reminder was sent. InventoryId: {InventoryId}", inventory.Id);
        }

        return sent;
    }

    private async Task SendSafelyAsync(
        Inventory inventory,
        string kind,
        Func<EmailMessage> createMessage,
        CancellationToken cancellationToken)
    {
        if (!_options.NotificationsEnabled)
        {
            _logger.LogInformation(
                "Inventory notifications are disabled; the {Kind} e-mail was not sent. InventoryId: {InventoryId}",
                kind,
                inventory.Id);
            return;
        }

        try
        {
            await _emailSender.SendAsync(createMessage(), cancellationToken);

            _logger.LogInformation("The inventory {Kind} e-mail was sent. InventoryId: {InventoryId}", kind, inventory.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "The inventory {Kind} e-mail could not be sent. InventoryId: {InventoryId}", kind, inventory.Id);
        }
    }

    private EmailMessage CreateMessage(Inventory inventory, string subjectTitle, string title, string lead, bool includeResults)
    {
        var subject = $"Eszközkezelő - {subjectTitle} - Áruház {inventory.Store.StoreNumber} ({inventory.Code})";

        if (_options.TestMode)
        {
            subject = $"[TEST] {subject}";
        }

        var counts = InventoryDetailsBuilder.CountItems(inventory);
        var differences = includeResults
            ? inventory.Items
                .Where(item => item.Result is InventoryItemResult.Missing or InventoryItemResult.Unexpected)
                .OrderBy(item => item.Result)
                .ThenBy(item => item.AssetType)
                .ThenBy(item => item.InventoryNumber)
                .ToArray()
            : [];

        return new EmailMessage(
            ToRecipients: ResolveRecipients(inventory.Store.StoreNumber),
            Subject: subject,
            TextBody: CreateTextBody(inventory, title, lead, counts, includeResults, differences),
            HtmlBody: CreateHtmlBody(inventory, title, lead, counts, includeResults, differences));
    }

    private string CreateTextBody(
        Inventory inventory,
        string title,
        string lead,
        InventoryCountsResponse counts,
        bool includeResults,
        IReadOnlyCollection<InventoryItem> differences)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Eszközkezelő - {title}");
        builder.AppendLine();
        builder.AppendLine(lead);
        builder.AppendLine();

        foreach (var (label, value) in DetailRows(inventory, counts))
        {
            builder.AppendLine($"{label}: {value}");
        }

        if (includeResults)
        {
            builder.AppendLine();
            builder.AppendLine($"Megvan: {counts.FoundCount}, Hiányzik: {counts.MissingCount}, Ismeretlen eszköz: {counts.UnexpectedCount}");

            if (differences.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Eredmény | Leltári szám | Eszköz | Típus | Gyári szám");

                foreach (var item in differences)
                {
                    builder.AppendLine(
                        $"{ResultLabel(item.Result)} | {item.InventoryNumber} | {item.AssetName} | " +
                        $"{AssetTypeLabels.Get(item.AssetType)} | {item.SerialNumber}");
                }
            }
        }

        var link = CreateLink(inventory);

        if (link is not null)
        {
            builder.AppendLine();
            builder.AppendLine($"Megnyitás: {link}");
        }

        return builder.ToString();
    }

    private string CreateHtmlBody(
        Inventory inventory,
        string title,
        string lead,
        InventoryCountsResponse counts,
        bool includeResults,
        IReadOnlyCollection<InventoryItem> differences)
    {
        const string cell = "padding: 8px 10px; border: 1px solid #cbd5e1; color: #0f172a; font-size: 14px;";
        const string header = "padding: 8px 10px; border: 1px solid #cbd5e1; font-size: 13px; text-align: left;";
        const string label = "padding: 6px 12px 6px 0; color: #475569; font-size: 14px; white-space: nowrap; vertical-align: top;";
        const string value = "padding: 6px 0; color: #0f172a; font-size: 14px;";

        var builder = new StringBuilder();

        builder.AppendLine(
            $"""
            <!doctype html>
            <html lang="hu">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{Encode(title)}</title>
            </head>
            <body style="margin: 0; padding: 24px; background-color: #f1f5f9; color: #0f172a; font-family: Arial, sans-serif;">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0"
                style="max-width: 800px; margin: 0 auto; border-collapse: collapse; background-color: #ffffff; border: 1px solid #e2e8f0;">
            <tr>
                <td style="padding: 20px 24px; background-color: #002b51; color: #ffffff;">
                    <strong style="font-size: 20px;">Eszközkezelő</strong>
                </td>
            </tr>
            <tr>
                <td style="padding: 24px;">
                    <h1 style="margin: 0; color: #002b51; font-size: 22px;">{Encode(title)}</h1>
                    <p style="margin: 8px 0 16px; color: #475569; line-height: 1.5;">{Encode(lead)}</p>
                    <table role="presentation" cellspacing="0" cellpadding="0" style="border-collapse: collapse;">
            """);

        foreach (var (rowLabel, rowValue) in DetailRows(inventory, counts))
        {
            builder.AppendLine($"""<tr><td style="{label}">{Encode(rowLabel)}</td><td style="{value}">{Encode(rowValue)}</td></tr>""");
        }

        builder.AppendLine("</table>");

        if (includeResults)
        {
            builder.AppendLine(
                $"""
                <p style="margin: 20px 0 8px; color: #0f172a; font-size: 15px;">
                    Megvan: <strong style="color: #1b6e34;">{counts.FoundCount}</strong> &middot;
                    Hiányzik: <strong style="color: #b91c1c;">{counts.MissingCount}</strong> &middot;
                    Ismeretlen eszköz: <strong style="color: #b45309;">{counts.UnexpectedCount}</strong>
                </p>
                """);

            if (differences.Count > 0)
            {
                builder.AppendLine(
                    $"""
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border-collapse: collapse; margin-top: 8px;">
                        <tr style="background-color: #eaf3f8; color: #002b51;">
                            <th style="{header}">Eredmény</th>
                            <th style="{header}">Leltári szám</th>
                            <th style="{header}">Eszköz</th>
                            <th style="{header}">Típus</th>
                            <th style="{header}">Gyári szám</th>
                        </tr>
                    """);

                foreach (var item in differences)
                {
                    var color = item.Result == InventoryItemResult.Missing ? "#b91c1c" : "#b45309";

                    builder.AppendLine(
                        $"""
                        <tr>
                            <td style="{cell} color: {color}; font-weight: bold;">{Encode(ResultLabel(item.Result))}</td>
                            <td style="{cell}">{item.InventoryNumber}</td>
                            <td style="{cell}">{Encode(item.AssetName)}</td>
                            <td style="{cell}">{Encode(AssetTypeLabels.Get(item.AssetType))}</td>
                            <td style="{cell}">{Encode(item.SerialNumber)}</td>
                        </tr>
                        """);
                }

                builder.AppendLine("</table>");
            }
            else
            {
                builder.AppendLine("""<p style="margin: 8px 0 0; color: #1b6e34;">Nincs eltérés.</p>""");
            }
        }

        var link = CreateLink(inventory);

        if (link is not null)
        {
            builder.AppendLine(
                $"""
                <p style="margin: 24px 0 0;">
                    <a href="{Encode(link)}" style="display: inline-block; padding: 10px 16px; background-color: #ffe600; color: #002b51; font-weight: bold; text-decoration: none; border-radius: 6px;">Leltár megnyitása</a>
                </p>
                """);
        }

        builder.AppendLine(
            """
                </td>
            </tr>
            </table>
            </body>
            </html>
            """);

        return builder.ToString();
    }

    private IEnumerable<(string Label, string Value)> DetailRows(Inventory inventory, InventoryCountsResponse counts)
    {
        yield return ("Leltár", $"{inventory.Code} ({TypeLabel(inventory.Type)})");
        yield return ("Áruház", $"{inventory.Store.StoreNumber} - {inventory.Store.Name}");
        yield return ("Kategóriák", string.Join(", ", inventory.AssetTypes.Select(AssetTypeLabels.Get)));
        yield return ("Várt tételek", counts.ExpectedCount.ToString(CultureInfo.InvariantCulture));
        yield return ("Határidő", FormatDate(inventory.DueDate));
        yield return ("Indította", inventory.CreatedByUserName);

        if (inventory.ClosedByUserName is not null)
        {
            var closedLabel = inventory.Status == InventoryStatus.Approved ? "Jóváhagyta" : "Visszavonta";
            yield return (closedLabel, inventory.ClosedByUserName);
        }

        if (!string.IsNullOrWhiteSpace(inventory.Note))
        {
            yield return ("Megjegyzés", inventory.Note);
        }
    }

    private IReadOnlyCollection<string> ResolveRecipients(string storeNumber)
    {
        if (_options.TestMode)
        {
            return string.IsNullOrWhiteSpace(_options.TestRecipientAddress)
                ? throw new InvalidOperationException("The test recipient address is required when test mode is enabled.")
                : [_options.TestRecipientAddress.Trim()];
        }

        var recipients = (_options.StoreRecipientAddressesTemplate ?? [])
            .Select(template => string.Format(CultureInfo.InvariantCulture, template.Trim(), storeNumber.Trim()))
            .Concat(_options.RecipientAddresses ?? [])
            .Select(address => address.Trim())
            .Where(address => address.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (recipients.Length == 0)
        {
            throw new InvalidOperationException("No inventory e-mail recipient is configured.");
        }

        return recipients;
    }

    private string? CreateLink(Inventory inventory)
    {
        if (string.IsNullOrWhiteSpace(_options.ApplicationUrl))
        {
            return null;
        }

        return $"{_options.ApplicationUrl.TrimEnd('/')}/administration/inventories/{inventory.Id}";
    }

    private static string TypeLabel(InventoryType type) => type switch
    {
        InventoryType.It => "IT leltár",
        InventoryType.Store => "Áruházi leltár",
        _ => "Leltár"
    };

    private static string ResultLabel(InventoryItemResult result) => result switch
    {
        InventoryItemResult.Missing => "Hiányzik",
        InventoryItemResult.Unexpected => "Ismeretlen eszköz",
        InventoryItemResult.Found => "Megvan",
        _ => "Nem ellenőrzött"
    };

    private static string FormatDate(DateOnly date) => date.ToString("yyyy.MM.dd.", CultureInfo.InvariantCulture);

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
