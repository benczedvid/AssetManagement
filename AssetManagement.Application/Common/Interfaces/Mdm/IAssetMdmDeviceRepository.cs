using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Application.Common.Interfaces.Mdm;

public interface IAssetMdmDeviceRepository
{
    /// <summary>
    /// Gets the tracked device link of an asset for the given MDM provider.
    /// </summary>
    Task<AssetMdmDevice?> GetForUpdateAsync(Guid assetId, string provider, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every tracked device link of the given MDM provider.
    /// </summary>
    Task<IReadOnlyList<AssetMdmDevice>> GetAllForUpdateAsync(string provider, CancellationToken cancellationToken = default);

    Task AddAsync(AssetMdmDevice device, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
