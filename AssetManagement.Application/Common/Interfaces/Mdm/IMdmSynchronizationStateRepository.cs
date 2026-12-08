using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Application.Common.Interfaces.Mdm;

public interface IMdmSynchronizationStateRepository
{
    /// <summary>
    /// Gets the tracked synchronization state of the given MDM provider.
    /// </summary>
    Task<MdmSynchronizationState?> GetForUpdateAsync(string provider, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the synchronization state of the given MDM provider, without tracking.
    /// </summary>
    Task<MdmSynchronizationState?> GetAsync(string provider, CancellationToken cancellationToken = default);

    Task AddAsync(MdmSynchronizationState state, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
