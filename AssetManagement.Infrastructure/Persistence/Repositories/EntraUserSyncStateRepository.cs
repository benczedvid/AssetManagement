using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories
{
    public sealed class EntraUserSyncStateRepository : IEntraUserSyncStateRepository
    {
        private readonly AppDbContext _dbContext;

        public EntraUserSyncStateRepository(AppDbContext dbContext)
        {
            ArgumentNullException.ThrowIfNull(dbContext);

            _dbContext = dbContext;
        }

        public Task<EntraUserSyncState?> GetUsersStateAsync(CancellationToken cancellationToken = default)
        {
            return _dbContext.EntraUserSyncStates.SingleOrDefaultAsync(
                state => state.Scope == EntraUserSyncState.UsersScope,
                cancellationToken);
        }

        public async Task AddAsync(EntraUserSyncState state, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(state);

            await _dbContext.EntraUserSyncStates.AddAsync(state, cancellationToken);
        }
    }
}
