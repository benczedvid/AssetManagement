using AssetManagement.Domain.Entities.Settings;

namespace AssetManagement.Application.Common.Interfaces.Settings;

public interface IApplicationSettingRepository
{
    Task<IReadOnlyList<ApplicationSetting>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApplicationSetting>> GetForUpdateAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken = default);

    void Add(ApplicationSetting setting);

    void AddChange(ApplicationSettingChange change);

    Task<(IReadOnlyList<ApplicationSettingChange> Items, int TotalCount)> GetChangesAsync(
        string? keyPrefix,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
