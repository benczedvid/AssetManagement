using System.Globalization;
using System.Net;
using System.Text;
using AssetManagement.Application.Common.Email;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Stores.AssetTargets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Stores.AssetDiscrepancyReport;

/// <summary>
/// Sends the weekly e-mail about the stores whose asset counts differ from the targets.
/// </summary>
/// <remarks>
/// Only asset types with a target are compared. A row is reported when
/// Target - (Active + Inactive) is not zero, and a store is reported when it
/// has at least one such row. Disposed assets are never counted.
/// </remarks>
public sealed class StoreAssetDiscrepancyReportService : IStoreAssetDiscrepancyReportService
{
    private readonly IStoreRepository _storeRepository;
    private readonly IStoreAssetTargetRepository _targetRepository;
    private readonly IEmailSender _emailSender;
    private readonly StoreAssetDiscrepancyReportOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<StoreAssetDiscrepancyReportService> _logger;

    public StoreAssetDiscrepancyReportService(
        IStoreRepository storeRepository,
        IStoreAssetTargetRepository targetRepository,
        IEmailSender emailSender,
        IOptionsMonitor<StoreAssetDiscrepancyReportOptions> options,
        TimeProvider timeProvider,
        ILogger<StoreAssetDiscrepancyReportService> logger)
    {
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(targetRepository);
        ArgumentNullException.ThrowIfNull(emailSender);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _storeRepository = storeRepository;
        _targetRepository = targetRepository;
        _emailSender = emailSender;
        _options = options.CurrentValue;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<StoreAssetDiscrepancyReportResult> SendAsync(CancellationToken cancellationToken)
    {
        ValidateOptions();

        cancellationToken.ThrowIfCancellationRequested();

        var generatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var stores = await _storeRepository.GetAllAsync(cancellationToken);
        var targets = await _targetRepository.GetAllAsync(cancellationToken);
        var counts = await _targetRepository.GetAssetCountsAsync(null, cancellationToken);

        var excludedStoreNumbers = new HashSet<string>(
            (_options.ExcludedStoreNumbers ?? []).Select(number => number.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var targetsByStore = targets.ToLookup(target => target.StoreId);
        var countsByStore = counts.ToLookup(count => count.StoreId);

        var storeGroups = stores
            .Where(store => !excludedStoreNumbers.Contains(store.StoreNumber))
            .Select(store => new StoreReportGroup(
                StoreNumber: store.StoreNumber,
                StoreName: store.Name,
                Rows: StoreAssetSummaryCalculator
                    .BuildRows(countsByStore[store.Id], targetsByStore[store.Id])
                    .Where(row => row.Discrepancy is not null and not 0)
                    .ToArray()))
            .Where(group => group.Rows.Count > 0)
            .OrderBy(group => group.StoreNumber.Length)
            .ThenBy(group => group.StoreNumber, StringComparer.Ordinal)
            .ToArray();

        var rowCount = storeGroups.Sum(group => group.Rows.Count);

        if (storeGroups.Length == 0)
        {
            _logger.LogInformation(
                "The store asset discrepancy report found no discrepancies. GeneratedAtUtc: {GeneratedAtUtc}",
                generatedAtUtc);

            return new StoreAssetDiscrepancyReportResult(0, 0, false, generatedAtUtc);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var message = new EmailMessage(
            ToRecipients: ResolveRecipientAddresses(),
            Subject: CreateSubject(generatedAtUtc),
            TextBody: CreateTextBody(storeGroups, generatedAtUtc),
            HtmlBody: CreateHtmlBody(storeGroups, generatedAtUtc));

        try
        {
            await _emailSender.SendAsync(message, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "The store asset discrepancy report could not be sent. StoreCount: {StoreCount}, RowCount: {RowCount}",
                storeGroups.Length,
                rowCount);

            throw;
        }

        _logger.LogInformation(
            "The store asset discrepancy report was sent. StoreCount: {StoreCount}, RowCount: {RowCount}, GeneratedAtUtc: {GeneratedAtUtc}",
            storeGroups.Length,
            rowCount,
            generatedAtUtc);

        return new StoreAssetDiscrepancyReportResult(storeGroups.Length, rowCount, true, generatedAtUtc);
    }

    private string CreateSubject(DateTime generatedAtUtc)
    {
        var local = ConvertToLocalTime(generatedAtUtc);
        var subject = $"{_options.Subject} - {ISOWeek.GetYear(local)}. {ISOWeek.GetWeekOfYear(local)}. hét";

        return _options.TestMode ? $"[TEST] {subject}" : subject;
    }

    private string CreateTextBody(IReadOnlyCollection<StoreReportGroup> storeGroups, DateTime generatedAtUtc)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Eszközkezelő - Heti eltérés riport");
        builder.AppendLine();
        builder.AppendLine($"Állapot: {FormatLocalTime(generatedAtUtc)}");
        builder.AppendLine($"Érintett áruházak száma: {storeGroups.Count}");
        builder.AppendLine("Eltérés = Összes (Aktív + Inaktív) - Meghatározott");
        builder.AppendLine();

        foreach (var group in storeGroups)
        {
            builder.AppendLine($"{group.StoreNumber} - {group.StoreName}");
            builder.AppendLine("Eszköztípus | Aktív | Inaktív | Összes | Meghatározott | Eltérés");

            foreach (var row in group.Rows)
            {
                builder.AppendLine(
                    $"{AssetTypeLabels.Get(row.AssetType)} | {row.ActiveCount} | {row.InactiveCount} | " +
                    $"{row.TotalCount} | {row.TargetCount} | {FormatDiscrepancy(row.Discrepancy!.Value)}");
            }

            builder.AppendLine();
        }

        builder.AppendLine(
            "Aktív: Áruházban és Áruházi használatban státuszú eszközök. " +
            "Inaktív: minden más státusz, a selejtezett eszközök nélkül. " +
            "Negatív eltérés: ennyi eszköz hiányzik, pozitív: ennyivel több van.");

        return builder.ToString();
    }

    private string CreateHtmlBody(IReadOnlyCollection<StoreReportGroup> storeGroups, DateTime generatedAtUtc)
    {
        const string cell = "padding: 8px 10px; border: 1px solid #cbd5e1; color: #0f172a; font-size: 14px;";
        const string numberCell = cell + " text-align: right;";
        const string header = "padding: 8px 10px; border: 1px solid #cbd5e1; font-size: 13px;";

        var builder = new StringBuilder();
        var generatedAtLocal = FormatLocalTime(generatedAtUtc);

        builder.AppendLine(
            """
            <!doctype html>
            <html lang="hu">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Eszközkezelő - Heti eltérés riport</title>
            </head>
            <body style="margin: 0; padding: 24px; background-color: #f1f5f9; color: #0f172a; font-family: Arial, sans-serif;">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0"
                style="max-width: 900px; margin: 0 auto; border-collapse: collapse; background-color: #ffffff; border: 1px solid #e2e8f0;">
            <tr>
                <td style="padding: 20px 24px; background-color: #002b51; color: #ffffff;">
                    <strong style="font-size: 20px;">Eszközkezelő</strong>
                </td>
            </tr>
            """);

        builder.AppendLine(
            $"""
            <tr>
                <td style="padding: 24px;">
                    <h1 style="margin: 0; color: #002b51; font-size: 22px;">Heti eltérés riport</h1>
                    <p style="margin: 8px 0 0; color: #475569; line-height: 1.5;">
                        Azok az áruházak és eszköztípusok, ahol az eszközök száma eltér a meghatározottól.
                        Eltérés = Összes (Aktív + Inaktív) &minus; Meghatározott.
                    </p>
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin: 20px 0; border-collapse: collapse;">
                        <tr>
                            <td style="width: 50%; padding: 16px; background-color: #eaf3f8; border: 1px solid #cbd5e1;">
                                <div style="color: #475569; font-size: 16px;">Érintett áruházak száma</div>
                                <div style="margin-top: 4px; color: #002b51; font-size: 24px; font-weight: bold;">{storeGroups.Count}</div>
                            </td>
                            <td style="width: 50%; padding: 16px; background-color: #eaf3f8; border: 1px solid #cbd5e1;">
                                <div style="color: #475569; font-size: 16px;">Állapot</div>
                                <div style="margin-top: 4px; color: #002b51; font-size: 24px; font-weight: bold;">{generatedAtLocal}</div>
                            </td>
                        </tr>
                    </table>
            """);

        foreach (var group in storeGroups)
        {
            builder.AppendLine(
                $"""
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0"
                    style="width: 100%; margin: 0 0 16px; border-collapse: collapse; border: 1px solid #cbd5e1;">
                    <tr>
                        <td colspan="6" style="padding: 14px 16px; background-color: #002b51; color: #ffffff;">
                            <strong style="font-size: 20px;">{WebUtility.HtmlEncode(group.StoreNumber)} - {WebUtility.HtmlEncode(group.StoreName)}</strong>
                        </td>
                    </tr>
                    <tr style="background-color: #eaf3f8; color: #002b51;">
                        <th style="{header} text-align: left;">Eszköztípus</th>
                        <th style="{header} text-align: right;">Aktív</th>
                        <th style="{header} text-align: right;">Inaktív</th>
                        <th style="{header} text-align: right;">Összes</th>
                        <th style="{header} text-align: right;">Meghatározott</th>
                        <th style="{header} text-align: right;">Eltérés</th>
                    </tr>
                """);

            foreach (var row in group.Rows)
            {
                var discrepancy = row.Discrepancy!.Value;
                var color = discrepancy > 0 ? "#b45309" : "#b91c1c";

                builder.AppendLine(
                    $"""
                    <tr>
                        <td style="{cell}">{WebUtility.HtmlEncode(AssetTypeLabels.Get(row.AssetType))}</td>
                        <td style="{numberCell}">{row.ActiveCount}</td>
                        <td style="{numberCell}">{row.InactiveCount}</td>
                        <td style="{numberCell}">{row.TotalCount}</td>
                        <td style="{numberCell}">{row.TargetCount}</td>
                        <td style="{numberCell} color: {color}; font-weight: bold;">{FormatDiscrepancy(discrepancy)}</td>
                    </tr>
                    """);
            }

            builder.AppendLine("</table>");
        }

        builder.AppendLine(
            $"""
                    <p style="margin: 8px 0 0; color: #64748b; font-size: 12px; line-height: 1.5;">
                        Aktív: Áruházban és Áruházi használatban státuszú eszközök.
                        Inaktív: minden más státusz, a selejtezett eszközök nélkül.
                        Negatív eltérés: ennyi eszköz hiányzik, pozitív: ennyivel több van.
                    </p>
                    <p style="margin: 8px 0 0; color: #64748b; font-size: 12px;">Készült: {generatedAtLocal}</p>
                </td>
            </tr>
            </table>
            </body>
            </html>
            """);

        return builder.ToString();
    }

    private static string FormatDiscrepancy(int discrepancy)
    {
        return discrepancy > 0
            ? $"+{discrepancy.ToString(CultureInfo.InvariantCulture)}"
            : discrepancy.ToString(CultureInfo.InvariantCulture);
    }

    private IReadOnlyCollection<string> ResolveRecipientAddresses()
    {
        if (_options.TestMode)
        {
            return [_options.TestRecipientAddress!.Trim()];
        }

        return _options.RecipientAddresses
            .Select(address => address.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private void ValidateOptions()
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("The store asset discrepancy report is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.TimeZoneId))
        {
            throw new InvalidOperationException("The report time zone identifier is required.");
        }

        if (string.IsNullOrWhiteSpace(_options.Subject))
        {
            throw new InvalidOperationException("The report subject is required.");
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException("The configured report time zone is invalid.", exception);
        }

        if (_options.TestMode)
        {
            if (string.IsNullOrWhiteSpace(_options.TestRecipientAddress))
            {
                throw new InvalidOperationException("The test recipient address is required when test mode is enabled.");
            }

            return;
        }

        if (_options.RecipientAddresses is null || _options.RecipientAddresses.Length == 0)
        {
            throw new InvalidOperationException("At least one report recipient address is required.");
        }

        if (_options.RecipientAddresses.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("Report recipient addresses cannot be empty.");
        }
    }

    private DateTime ConvertToLocalTime(DateTime utcDateTime)
    {
        var utcValue = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);

        return TimeZoneInfo.ConvertTimeFromUtc(utcValue, timeZone);
    }

    private string FormatLocalTime(DateTime utcDateTime)
    {
        return ConvertToLocalTime(utcDateTime).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private sealed record StoreReportGroup(
        string StoreNumber,
        string StoreName,
        IReadOnlyCollection<StoreAssetSummaryRowResponse> Rows);
}
