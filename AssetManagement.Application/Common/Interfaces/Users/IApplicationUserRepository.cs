using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Common.Interfaces.Users
{
    public interface IApplicationUserRepository
    {
        Task<IReadOnlyList<ApplicationUser>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ApplicationUser?>GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<ApplicationUser?> GetByEntraIdentityAsync(Guid entraObjectId, Guid entraTenantId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Returns every tracked user of the tenant, keyed by the Entra object identifier.
        /// </summary>
        Task<IReadOnlyDictionary<Guid, ApplicationUser>> GetAllByEntraTenantAsync(Guid entraTenantId, CancellationToken cancellationToken = default);
        Task AddAsync(ApplicationUser user, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
