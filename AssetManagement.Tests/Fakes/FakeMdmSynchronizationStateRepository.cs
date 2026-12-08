using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Tests.Fakes;

public sealed class FakeMdmSynchronizationStateRepository : IMdmSynchronizationStateRepository
{
    private readonly List<MdmSynchronizationState> _states = [];

    public IReadOnlyList<MdmSynchronizationState> States => _states;

    public int SaveChangesCallCount { get; private set; }

    public void Seed(MdmSynchronizationState state) => _states.Add(state);

    public Task<MdmSynchronizationState?> GetForUpdateAsync(string provider, CancellationToken cancellationToken = default) =>
        Task.FromResult(_states.SingleOrDefault(state => state.Provider == provider));

    public Task<MdmSynchronizationState?> GetAsync(string provider, CancellationToken cancellationToken = default) =>
        Task.FromResult(_states.SingleOrDefault(state => state.Provider == provider));

    public Task AddAsync(MdmSynchronizationState state, CancellationToken cancellationToken = default)
    {
        _states.Add(state);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}
