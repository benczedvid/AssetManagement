using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Exceptions;
using AssetManagement.Application.Settings.Models;
using AssetManagement.Application.Settings.Runtime;
using AssetManagement.Domain.Entities.Settings;

namespace AssetManagement.Application.Settings.GetSettingSection;

/// <summary>
/// Builds the API responses of setting sections from their current values.
/// </summary>
public sealed class SettingSectionResponseBuilder
{
    private readonly IReadOnlyDictionary<string, ISettingsSectionAccessor> _accessors;
    private readonly IApplicationSettingRepository _repository;
    private readonly IScheduledJobService _scheduledJobService;

    public SettingSectionResponseBuilder(
        IEnumerable<ISettingsSectionAccessor> accessors,
        IApplicationSettingRepository repository,
        IScheduledJobService scheduledJobService)
    {
        ArgumentNullException.ThrowIfNull(accessors);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(scheduledJobService);

        _accessors = accessors.ToDictionary(accessor => accessor.Section.Name, StringComparer.OrdinalIgnoreCase);
        _repository = repository;
        _scheduledJobService = scheduledJobService;
    }

    public ISettingsSectionAccessor GetAccessor(string sectionName) =>
        _accessors.TryGetValue(sectionName, out var accessor)
            ? accessor
            : throw new SettingSectionNotFoundException(sectionName);

    public async Task<IReadOnlyList<SettingSectionSummaryResponse>> BuildSummariesAsync(CancellationToken cancellationToken)
    {
        var stored = await _repository.GetAllAsync(cancellationToken);
        var result = new List<SettingSectionSummaryResponse>();

        foreach (var section in ApplicationSettingDefinitions.Sections)
        {
            var accessor = GetAccessor(section.Name);
            var values = accessor.GetCurrentValues();
            var (modifiedAt, modifiedBy) = FindLastModification(section, stored);

            result.Add(new SettingSectionSummaryResponse(
                section.Name,
                section.Kind.ToString(),
                section.Title,
                section.Description,
                IsEnabled(section, values),
                DescribeSchedule(section, values),
                section.TestModeProperty is null ? null : ReadBoolean(values, $"{section.Name}:{section.TestModeProperty}"),
                await GetNextRunTimeAsync(section, cancellationToken),
                modifiedAt,
                modifiedBy));
        }

        return result;
    }

    public async Task<SettingSectionResponse> BuildAsync(string sectionName, CancellationToken cancellationToken)
    {
        var accessor = GetAccessor(sectionName);
        var section = accessor.Section;
        var values = accessor.GetCurrentValues();
        var stored = await _repository.GetAllAsync(cancellationToken);
        var (modifiedAt, modifiedBy) = FindLastModification(section, stored);

        var fields = section.Fields
            .Select(field => new SettingFieldResponse(
                field.Key,
                field.Label,
                field.Description,
                field.Type.ToString(),
                field.Group,
                SettingValueFormatter.ToApiValue(field, values.GetValueOrDefault(field.Key))))
            .ToArray();

        return new SettingSectionResponse(
            section.Name,
            section.Kind.ToString(),
            section.Title,
            section.Description,
            SettingValueFormatter.ComputeVersion(values),
            IsEnabled(section, values),
            DescribeSchedule(section, values),
            section.HasScheduledJob,
            await GetNextRunTimeAsync(section, cancellationToken),
            modifiedAt,
            modifiedBy,
            fields);
    }

    private async Task<DateTimeOffset?> GetNextRunTimeAsync(SettingSectionDefinition section, CancellationToken cancellationToken) =>
        section.HasScheduledJob
            ? await _scheduledJobService.GetNextRunTimeAsync(section.Name, cancellationToken)
            : null;

    private static bool IsEnabled(SettingSectionDefinition section, IReadOnlyDictionary<string, string?> values) =>
        ReadBoolean(values, $"{section.Name}:{section.EnabledProperty}");

    private static bool ReadBoolean(IReadOnlyDictionary<string, string?> values, string key) =>
        bool.TryParse(values.GetValueOrDefault(key), out var value) && value;

    private static string DescribeSchedule(SettingSectionDefinition section, IReadOnlyDictionary<string, string?> values)
    {
        if (section.ScheduleProperty is not null)
        {
            return SimpleSchedule.DescribeCron(values.GetValueOrDefault($"{section.Name}:{section.ScheduleProperty}"));
        }

        if (section.IntervalProperty is not null)
        {
            var field = section.FindField($"{section.Name}:{section.IntervalProperty}")!;
            var text = SettingValueFormatter.ToDisplayText(field, values.GetValueOrDefault(field.Key));

            return $"{text}enként";
        }

        return string.Empty;
    }

    private static (DateTime? ModifiedAtUtc, string? ModifiedBy) FindLastModification(
        SettingSectionDefinition section,
        IReadOnlyList<ApplicationSetting> stored)
    {
        var last = stored
            .Where(setting => setting.UpdatedByUserId is not null && section.FindField(setting.Key) is not null)
            .MaxBy(setting => setting.UpdatedAtUtc);

        return last is null ? (null, null) : (last.UpdatedAtUtc, last.UpdatedByDisplayName);
    }
}
