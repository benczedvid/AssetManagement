using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Mdm;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class MdmSynchronizationStateRepository : IMdmSynchronizationStateRepository
{
    private readonly AppDbContext _dbContext;

    public MdmSynchronizationStateRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<MdmSynchronizationState?> GetForUpdateAsync(string provider, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return _dbContext.MdmSynchronizationStates
            .SingleOrDefaultAsync(state => state.Provider == provider, cancellationToken);
    }

    public Task<MdmSynchronizationState?> GetAsync(string provider, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return _dbContext.MdmSynchronizationStates
            .AsNoTracking()
            .SingleOrDefaultAsync(state => state.Provider == provider, cancellationToken);
    }

    public async Task AddAsync(MdmSynchronizationState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        await _dbContext.MdmSynchronizationStates.AddAsync(state, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
