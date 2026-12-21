using AssetManagement.Application.Common.Interfaces.DeviceTelemetry;
using AssetManagement.Domain.Entities.DeviceTelemetry;

namespace AssetManagement.Tests.Fakes;

public sealed class FakeAssetBatteryReadingRepository : IAssetBatteryReadingRepository
{
    private readonly List<AssetBatteryReading> _readings = [];

    public IReadOnlyList<AssetBatteryReading> Readings => _readings;

    public int SaveChangesCallCount { get; private set; }

    public Task AddAsync(AssetBatteryReading reading, CancellationToken cancellationToken = default)
    {
        _readings.Add(reading);

        return Task.CompletedTask;
    }

    public Task<AssetBatteryReading?> GetLatestAsync(Guid assetId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_readings
            .Where(reading => reading.AssetId == assetId)
            .OrderByDescending(reading => reading.RecordedAtUtc)
            .FirstOrDefault());

    public Task<IReadOnlyList<AssetBatteryReading>> GetRecordedSinceAsync(Guid assetId, DateTime fromUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AssetBatteryReading>>(_readings
            .Where(reading => reading.AssetId == assetId && reading.RecordedAtUtc >= fromUtc)
            .OrderBy(reading => reading.RecordedAtUtc)
            .ToList());

    public Task<int> DeleteRecordedBeforeAsync(Guid assetId, DateTime beforeUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult(_readings.RemoveAll(reading => reading.AssetId == assetId && reading.RecordedAtUtc < beforeUtc));

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;

        return Task.CompletedTask;
    }
}
