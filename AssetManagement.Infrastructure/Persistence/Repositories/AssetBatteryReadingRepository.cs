using AssetManagement.Application.Common.Interfaces.DeviceTelemetry;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class AssetBatteryReadingRepository : IAssetBatteryReadingRepository
{
    private readonly AppDbContext _dbContext;

    public AssetBatteryReadingRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task AddAsync(AssetBatteryReading reading, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reading);

        await _dbContext.AssetBatteryReadings.AddAsync(reading, cancellationToken);
    }

    public Task<AssetBatteryReading?> GetLatestAsync(Guid assetId, CancellationToken cancellationToken = default)
    {
        return _dbContext.AssetBatteryReadings
            .AsNoTracking()
            .Where(reading => reading.AssetId == assetId)
            .OrderByDescending(reading => reading.RecordedAtUtc)
            .ThenByDescending(reading => reading.ReceivedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssetBatteryReading>> GetRecordedSinceAsync(
        Guid assetId,
        DateTime fromUtc,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.AssetBatteryReadings
            .AsNoTracking()
            .Where(reading => reading.AssetId == assetId && reading.RecordedAtUtc >= fromUtc)
            .OrderBy(reading => reading.RecordedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<int> DeleteRecordedBeforeAsync(Guid assetId, DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return _dbContext.AssetBatteryReadings
            .Where(reading => reading.AssetId == assetId && reading.RecordedAtUtc < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
