using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Catalog;

/// <summary>
/// Lists the manufacturers and models of the asset catalog.
/// </summary>
/// <remarks>
/// The asset form asks for the selectable items only: the manufacturers that have an active
/// model in the chosen category, then the active models of the chosen manufacturer in that
/// category. The catalog admin page asks for everything, archived items included.
/// </remarks>
public sealed class AssetCatalogQueryHandler
{
    private readonly IAssetCatalogRepository _repository;

    public AssetCatalogQueryHandler(IAssetCatalogRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public Task<IReadOnlyList<ManufacturerSummary>> GetManufacturersAsync(
        AssetType? assetType,
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        ValidateAssetType(assetType);

        return _repository.GetManufacturersAsync(assetType, selectableOnly: !includeArchived, cancellationToken);
    }

    public Task<IReadOnlyList<AssetModelSummary>> GetModelsAsync(
        AssetType? assetType,
        Guid? manufacturerId,
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        ValidateAssetType(assetType);

        if (manufacturerId == Guid.Empty)
        {
            throw new ArgumentException("The manufacturer identifier cannot be empty.", nameof(manufacturerId));
        }

        return _repository.GetModelsAsync(assetType, manufacturerId, selectableOnly: !includeArchived, cancellationToken);
    }

    private static void ValidateAssetType(AssetType? assetType)
    {
        if (assetType is not null && (assetType == AssetType.Unknown || !Enum.IsDefined(assetType.Value)))
        {
            throw new ArgumentException("A valid asset type must be specified.", nameof(assetType));
        }
    }
}
