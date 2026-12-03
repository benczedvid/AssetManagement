using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Common.Interfaces.Users
{
    public interface IEntraUserSyncStateRepository
    {
        /// <summary>
        /// Returns the tracked user synchronization state, or <c>null</c> when no synchronization has run yet.
        /// </summary>
        Task<EntraUserSyncState?> GetUsersStateAsync(CancellationToken cancellationToken = default);

        Task AddAsync(EntraUserSyncState state, CancellationToken cancellationToken = default);
    }
}
