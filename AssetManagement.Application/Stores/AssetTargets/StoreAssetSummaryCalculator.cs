using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Application.Stores.AssetTargets;

/// <summary>
/// Merges the asset counts and the targets of stores into rows.
/// </summary>
public static class StoreAssetSummaryCalculator
{
    public static readonly IReadOnlySet<AssetStatus> ActiveStatuses = new HashSet<AssetStatus>
    {
        AssetStatus.In_Store,
        AssetStatus.Used_In_Store
    };

    /// <summary>
    /// Builds the rows of one store. An asset type is listed when the store has
    /// non-disposed assets of that type, or a target for it.
    /// </summary>
    public static IReadOnlyList<StoreAssetSummaryRowResponse> BuildRows(
        IEnumerable<StoreAssetCount> counts,
        IEnumerable<StoreAssetTarget> targets)
    {
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(targets);

        var countsByType = counts
            .GroupBy(count => count.AssetType)
            .ToDictionary(
                group => group.Key,
                group => (Active: group.Sum(c => c.ActiveCount), Inactive: group.Sum(c => c.InactiveCount)));

        var targetsByType = targets.ToDictionary(target => target.AssetType, target => target.TargetCount);

        return countsByType.Keys
            .Where(type => countsByType[type].Active + countsByType[type].Inactive > 0)
            .Union(targetsByType.Keys)
            .OrderBy(type => (int)type)
            .Select(type =>
            {
                var (active, inactive) = countsByType.GetValueOrDefault(type);
                var total = active + inactive;
                int? target = targetsByType.TryGetValue(type, out var value) ? value : null;

                return new StoreAssetSummaryRowResponse(
                    AssetType: type,
                    ActiveCount: active,
                    InactiveCount: inactive,
                    TotalCount: total,
                    TargetCount: target,
                    Discrepancy: total - target);
            })
            .ToArray();
    }
}
