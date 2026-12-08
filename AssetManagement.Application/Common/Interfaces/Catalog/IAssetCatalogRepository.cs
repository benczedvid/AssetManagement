using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;

namespace AssetManagement.Application.Common.Interfaces.Catalog;

/// <summary>
/// Stores the manufacturers and models of the asset catalog.
/// </summary>
public interface IAssetCatalogRepository
{
    Task AddManufacturerAsync(Manufacturer manufacturer, CancellationToken cancellationToken = default);

    Task AddModelAsync(AssetModel model, CancellationToken cancellationToken = default);

    Task<Manufacturer?> GetManufacturerForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a model for update, together with its manufacturer.
    /// </summary>
    Task<AssetModel?> GetModelForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether another manufacturer has the same name, ignoring letter case.
    /// </summary>
    Task<bool> ManufacturerNameExistsAsync(string name, Guid? excludedId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether another model of the manufacturer has the same name, ignoring letter case.
    /// </summary>
    Task<bool> ModelNameExistsAsync(Guid manufacturerId, string name, Guid? excludedId, CancellationToken cancellationToken = default);

    Task<int> CountAssetsOfModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists manufacturers by name.
    /// </summary>
    /// <param name="assetType">Only manufacturers that have a model in this category.</param>
    /// <param name="selectableOnly">Only active manufacturers with at least one active model (in the category, when given).</param>
    /// <param name="cancellationToken"></param>
    Task<IReadOnlyList<ManufacturerSummary>> GetManufacturersAsync(
        AssetType? assetType,
        bool selectableOnly,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists models by manufacturer and name.
    /// </summary>
    /// <param name="assetType">Only models of this category.</param>
    /// <param name="manufacturerId">Only models of this manufacturer.</param>
    /// <param name="selectableOnly">Only active models of active manufacturers.</param>
    /// <param name="cancellationToken"></param>
    Task<IReadOnlyList<AssetModelSummary>> GetModelsAsync(
        AssetType? assetType,
        Guid? manufacturerId,
        bool selectableOnly,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the changes and, in the same transaction, copies the current catalog names onto
    /// the assets of the given manufacturer or model.
    /// </summary>
    Task SaveChangesAndRefreshAssetNamesAsync(
        Guid? manufacturerId,
        Guid? modelId,
        CancellationToken cancellationToken = default);
}
