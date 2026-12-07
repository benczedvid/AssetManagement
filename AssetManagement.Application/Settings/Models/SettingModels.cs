namespace AssetManagement.Application.Settings.Models;

public sealed record SettingSectionSummaryResponse(
    string Name,
    string Kind,
    string Title,
    string Description,
    bool Enabled,
    string ScheduleDescription,
    bool? TestMode,
    DateTimeOffset? NextRunAtUtc,
    DateTime? LastModifiedAtUtc,
    string? LastModifiedBy);

public sealed record SettingSectionResponse(
    string Name,
    string Kind,
    string Title,
    string Description,
    string Version,
    bool Enabled,
    string ScheduleDescription,
    bool CanRunNow,
    DateTimeOffset? NextRunAtUtc,
    DateTime? LastModifiedAtUtc,
    string? LastModifiedBy,
    IReadOnlyList<SettingFieldResponse> Fields);

public sealed record SettingFieldResponse(
    string Key,
    string Label,
    string? Description,
    string Type,
    string Group,
    object? Value);

/// <summary>
/// A simplified schedule as shown in the UI.
/// </summary>
/// <param name="Time">The time of day (HH:mm), or null for a custom schedule.</param>
/// <param name="Days">The days of the week (MON … SUN), empty for a custom schedule.</param>
/// <param name="CustomCron">The cron expression, if it cannot be shown as a simplified schedule.</param>
/// <param name="Description">A short Hungarian description.</param>
public sealed record ScheduleValue(
    string? Time,
    IReadOnlyList<string> Days,
    string? CustomCron,
    string Description);

public sealed record SettingChangeResponse(
    Guid Id,
    string Key,
    string SectionName,
    string SectionTitle,
    string FieldLabel,
    string OldValue,
    string NewValue,
    DateTime ChangedAtUtc,
    string ChangedBy);

public sealed record SettingChangesResponse(
    IReadOnlyList<SettingChangeResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
