using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;

namespace AssetManagement.Tests.Fakes;

public sealed class FakeAssetCatalogRepository : IAssetCatalogRepository
{
    public List<Manufacturer> Manufacturers { get; } = [];

    public List<AssetModel> Models { get; } = [];

    /// <summary>Asset counts by model identifier.</summary>
    public Dictionary<Guid, int> AssetCounts { get; } = [];

    public int SaveChangesCallCount { get; private set; }

    public List<(Guid? ManufacturerId, Guid? ModelId)> RefreshCalls { get; } = [];

    public Manufacturer SeedManufacturer(string name, bool isActive = true)
    {
        var manufacturer = Manufacturer.Create(name);

        if (!isActive)
        {
            manufacturer.Archive();
        }

        Manufacturers.Add(manufacturer);
        return manufacturer;
    }

    public AssetModel SeedModel(Manufacturer manufacturer, AssetType assetType, string name, bool isActive = true)
    {
        var model = AssetModel.Create(manufacturer, assetType, name);

        if (!isActive)
        {
            model.Archive();
        }

        Models.Add(model);
        return model;
    }

    public Task AddManufacturerAsync(Manufacturer manufacturer, CancellationToken cancellationToken = default)
    {
        Manufacturers.Add(manufacturer);
        return Task.CompletedTask;
    }

    public Task AddModelAsync(AssetModel model, CancellationToken cancellationToken = default)
    {
        Models.Add(model);
        return Task.CompletedTask;
    }

    public Task<Manufacturer?> GetManufacturerForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Manufacturers.SingleOrDefault(manufacturer => manufacturer.Id == id));
    }

    public Task<AssetModel?> GetModelForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Models.SingleOrDefault(model => model.Id == id));
    }

    public Task<bool> ManufacturerNameExistsAsync(string name, Guid? excludedId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Manufacturers.Any(manufacturer =>
            string.Equals(manufacturer.Name, name, StringComparison.OrdinalIgnoreCase) &&
            manufacturer.Id != excludedId));
    }

    public Task<bool> ModelNameExistsAsync(Guid manufacturerId, string name, Guid? excludedId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Models.Any(model =>
            model.ManufacturerId == manufacturerId &&
            string.Equals(model.Name, name, StringComparison.OrdinalIgnoreCase) &&
            model.Id != excludedId));
    }

    public Task<int> CountAssetsOfModelAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(AssetCounts.GetValueOrDefault(modelId));
    }

    public Task<IReadOnlyList<ManufacturerSummary>> GetManufacturersAsync(
        AssetType? assetType,
        bool selectableOnly,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ManufacturerSummary> result = Manufacturers
            .Where(manufacturer => !selectableOnly || manufacturer.IsActive)
            .Where(manufacturer => (assetType is null && !selectableOnly) || Models.Any(model =>
                model.ManufacturerId == manufacturer.Id &&
                (assetType is null || model.AssetType == assetType) &&
                (!selectableOnly || model.IsActive)))
            .OrderBy(manufacturer => manufacturer.Name, StringComparer.Ordinal)
            .Select(manufacturer => new ManufacturerSummary(
                manufacturer.Id,
                manufacturer.Name,
                manufacturer.IsActive,
                Models.Count(model => model.ManufacturerId == manufacturer.Id),
                Models.Where(model => model.ManufacturerId == manufacturer.Id).Sum(model => AssetCounts.GetValueOrDefault(model.Id))))
            .ToList();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<AssetModelSummary>> GetModelsAsync(
        AssetType? assetType,
        Guid? manufacturerId,
        bool selectableOnly,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AssetModelSummary> result = Models
            .Where(model => assetType is null || model.AssetType == assetType)
            .Where(model => manufacturerId is null || model.ManufacturerId == manufacturerId)
            .Where(model => !selectableOnly || model.IsSelectable)
            .OrderBy(model => model.Manufacturer.Name, StringComparer.Ordinal)
            .ThenBy(model => model.Name, StringComparer.Ordinal)
            .Select(model => new AssetModelSummary(
                model.Id,
                model.ManufacturerId,
                model.Manufacturer.Name,
                model.Manufacturer.IsActive,
                model.AssetType,
                model.Name,
                model.IsActive,
                AssetCounts.GetValueOrDefault(model.Id)))
            .ToList();

        return Task.FromResult(result);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }

    public Task SaveChangesAndRefreshAssetNamesAsync(Guid? manufacturerId, Guid? modelId, CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        RefreshCalls.Add((manufacturerId, modelId));
        return Task.CompletedTask;
    }
}
