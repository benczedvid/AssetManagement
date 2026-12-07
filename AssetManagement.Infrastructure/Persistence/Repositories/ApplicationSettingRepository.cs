using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Domain.Entities.Settings;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class ApplicationSettingRepository : IApplicationSettingRepository
{
    private readonly AppDbContext _dbContext;

    public ApplicationSettingRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ApplicationSetting>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.ApplicationSettings
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ApplicationSetting>> GetForUpdateAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(keys);

        return await _dbContext.ApplicationSettings
            .Where(setting => keys.Contains(setting.Key))
            .ToListAsync(cancellationToken);
    }

    public void Add(ApplicationSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);

        _dbContext.ApplicationSettings.Add(setting);
    }

    public void AddChange(ApplicationSettingChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        _dbContext.ApplicationSettingChanges.Add(change);
    }

    public async Task<(IReadOnlyList<ApplicationSettingChange> Items, int TotalCount)> GetChangesAsync(
        string? keyPrefix,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ApplicationSettingChanges.AsNoTracking();

        if (!string.IsNullOrEmpty(keyPrefix))
        {
            query = query.Where(change => change.Key.StartsWith(keyPrefix));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(change => change.ChangedAtUtc)
            .ThenBy(change => change.Key)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
