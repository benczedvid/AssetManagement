using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Settings.Exceptions;
using AssetManagement.Application.Settings.GetSettingSection;
using AssetManagement.Application.Settings.Models;
using AssetManagement.Application.Settings.Runtime;
using AssetManagement.Domain.Entities.Settings;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Settings.UpdateSettingSection;

/// <summary>
/// Validates and saves new values of a setting section, records every change,
/// and applies the new values immediately.
/// </summary>
public sealed class UpdateSettingSectionHandler
{
    private readonly SettingSectionResponseBuilder _builder;
    private readonly IApplicationSettingRepository _repository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly ApplicationSettingsInitializer _settingsLoader;
    private readonly IScheduleSynchronizer _scheduleSynchronizer;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UpdateSettingSectionHandler> _logger;

    public UpdateSettingSectionHandler(
        SettingSectionResponseBuilder builder,
        IApplicationSettingRepository repository,
        ICurrentApplicationUserResolver currentUserResolver,
        ApplicationSettingsInitializer settingsLoader,
        IScheduleSynchronizer scheduleSynchronizer,
        TimeProvider timeProvider,
        ILogger<UpdateSettingSectionHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(settingsLoader);
        ArgumentNullException.ThrowIfNull(scheduleSynchronizer);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _builder = builder;
        _repository = repository;
        _currentUserResolver = currentUserResolver;
        _settingsLoader = settingsLoader;
        _scheduleSynchronizer = scheduleSynchronizer;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<SettingSectionResponse> HandleAsync(
        string sectionName,
        UpdateSettingSectionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Values);

        var accessor = _builder.GetAccessor(sectionName);
        var section = accessor.Section;
        var currentValues = accessor.GetCurrentValues();

        if (!string.Equals(request.Version, SettingValueFormatter.ComputeVersion(currentValues), StringComparison.OrdinalIgnoreCase))
        {
            throw new SettingsVersionConflictException();
        }

        var proposedValues = new Dictionary<string, string?>(currentValues, StringComparer.OrdinalIgnoreCase);
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in request.Values)
        {
            var field = section.FindField(key);

            if (field is null)
            {
                errors[key] = ["Ez a beállítás nem módosítható."];
                continue;
            }

            if (SettingValueParser.TryParse(field, value, currentValues.GetValueOrDefault(field.Key), out var storedValue, out var error))
            {
                proposedValues[field.Key] = storedValue;
            }
            else
            {
                errors[field.Key] = [error!];
            }
        }

        if (errors.Count == 0)
        {
            foreach (var (key, messages) in accessor.Validate(proposedValues))
            {
                errors[key] = messages;
            }
        }

        if (errors.Count > 0)
        {
            throw new SettingsValidationException(errors);
        }

        var changedFields = section.Fields
            .Where(field => !string.Equals(currentValues.GetValueOrDefault(field.Key), proposedValues[field.Key], StringComparison.Ordinal))
            .ToArray();

        if (changedFields.Length == 0)
        {
            return await _builder.BuildAsync(section.Name, cancellationToken);
        }

        var user = await _currentUserResolver.ResolveAsync(cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var storedSettings = (await _repository.GetForUpdateAsync(changedFields.Select(field => field.Key).ToArray(), cancellationToken))
            .ToDictionary(setting => setting.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var field in changedFields)
        {
            var oldValue = currentValues.GetValueOrDefault(field.Key);
            var newValue = proposedValues[field.Key];

            if (storedSettings.TryGetValue(field.Key, out var setting))
            {
                setting.Update(newValue, now, user.Id, user.DisplayName);
            }
            else
            {
                _repository.Add(ApplicationSetting.Create(field.Key, newValue, now, user.Id, user.DisplayName));
            }

            _repository.AddChange(ApplicationSettingChange.Create(field.Key, oldValue, newValue, now, user.Id, user.DisplayName));
        }

        await _repository.SaveChangesAsync(cancellationToken);
        await _settingsLoader.ReloadAsync(cancellationToken);

        if (section.HasScheduledJob)
        {
            await _scheduleSynchronizer.ApplyAsync(section.Name, cancellationToken);
        }

        _logger.LogInformation(
            "User {UserId} changed {SettingCount} settings in section {SectionName}: {SettingKeys}",
            user.Id,
            changedFields.Length,
            section.Name,
            string.Join(", ", changedFields.Select(field => field.Key)));

        return await _builder.BuildAsync(section.Name, cancellationToken);
    }
}
