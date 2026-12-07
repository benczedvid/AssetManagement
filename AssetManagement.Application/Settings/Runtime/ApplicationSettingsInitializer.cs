using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Domain.Entities.Settings;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Copies the editable settings from the configuration files into the database
/// on first start, and loads the stored values into <see cref="ApplicationSettingsCache"/>.
/// </summary>
/// <remarks>
/// After the first start the database is the source of the allow-listed settings.
/// A setting added to <see cref="ApplicationSettingDefinitions"/> later is copied
/// the next time the application starts.
/// </remarks>
public sealed class ApplicationSettingsInitializer
{
    private readonly IApplicationSettingRepository _repository;
    private readonly IEnumerable<ISettingsSectionAccessor> _accessors;
    private readonly ApplicationSettingsCache _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ApplicationSettingsInitializer> _logger;

    public ApplicationSettingsInitializer(
        IApplicationSettingRepository repository,
        IEnumerable<ISettingsSectionAccessor> accessors,
        ApplicationSettingsCache cache,
        TimeProvider timeProvider,
        ILogger<ApplicationSettingsInitializer> logger)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(accessors);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _repository = repository;
        _accessors = accessors;
        _cache = cache;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var stored = await _repository.GetAllAsync(cancellationToken);
        var storedKeys = stored.Select(setting => setting.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var seededCount = 0;

        // The cache is still empty here, so the current values come from appsettings and environment variables.
        foreach (var accessor in _accessors)
        {
            foreach (var (key, value) in accessor.GetCurrentValues())
            {
                if (storedKeys.Contains(key))
                {
                    continue;
                }

                _repository.Add(ApplicationSetting.CreateInitial(key, value, now));
                seededCount++;
            }
        }

        if (seededCount > 0)
        {
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Copied {SettingCount} application settings from the configuration files to the database.",
                seededCount);
        }

        await ReloadAsync(cancellationToken);
    }

    public async Task ReloadAsync(CancellationToken cancellationToken)
    {
        var stored = await _repository.GetAllAsync(cancellationToken);

        _cache.Replace(stored
            .Where(setting => ApplicationSettingDefinitions.FindField(setting.Key) is not null)
            .Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)));
    }
}
