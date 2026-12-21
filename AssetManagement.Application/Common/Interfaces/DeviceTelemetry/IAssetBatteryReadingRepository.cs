using AssetManagement.Domain.Entities.DeviceTelemetry;

namespace AssetManagement.Application.Common.Interfaces.DeviceTelemetry;

public interface IAssetBatteryReadingRepository
{
    Task AddAsync(AssetBatteryReading reading, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest reading of an asset, or null when the asset has none.
    /// </summary>
    Task<AssetBatteryReading?> GetLatestAsync(Guid assetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the readings of an asset recorded at or after the given time, oldest first.
    /// </summary>
    Task<IReadOnlyList<AssetBatteryReading>> GetRecordedSinceAsync(Guid assetId, DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the readings of an asset recorded before the given time.
    /// </summary>
    Task<int> DeleteRecordedBeforeAsync(Guid assetId, DateTime beforeUtc, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
