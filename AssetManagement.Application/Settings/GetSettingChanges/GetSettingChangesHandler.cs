using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Exceptions;
using AssetManagement.Application.Settings.Models;
using AssetManagement.Application.Settings.Runtime;

namespace AssetManagement.Application.Settings.GetSettingChanges;

/// <summary>
/// Returns the setting change log, newest first.
/// </summary>
public sealed class GetSettingChangesHandler
{
    public const int MaxPageSize = 100;

    private readonly IApplicationSettingRepository _repository;

    public GetSettingChangesHandler(IApplicationSettingRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;
    }

    public async Task<SettingChangesResponse> HandleAsync(
        string? sectionName,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        string? keyPrefix = null;

        if (!string.IsNullOrWhiteSpace(sectionName))
        {
            var section = ApplicationSettingDefinitions.FindSection(sectionName)
                ?? throw new SettingSectionNotFoundException(sectionName);

            keyPrefix = $"{section.Name}:";
        }

        var (items, totalCount) = await _repository.GetChangesAsync(keyPrefix, page, pageSize, cancellationToken);

        var responses = items
            .Select(change =>
            {
                var field = ApplicationSettingDefinitions.FindField(change.Key);
                var section = field is null ? null : ApplicationSettingDefinitions.FindSection(field.SectionName);

                return new SettingChangeResponse(
                    change.Id,
                    change.Key,
                    section?.Name ?? change.Key.Split(':')[0],
                    section?.Title ?? change.Key.Split(':')[0],
                    field?.Label ?? change.Key,
                    field is null ? change.OldValue ?? string.Empty : SettingValueFormatter.ToDisplayText(field, change.OldValue),
                    field is null ? change.NewValue ?? string.Empty : SettingValueFormatter.ToDisplayText(field, change.NewValue),
                    change.ChangedAtUtc,
                    change.ChangedByDisplayName);
            })
            .ToArray();

        return new SettingChangesResponse(responses, totalCount, page, pageSize);
    }
}
