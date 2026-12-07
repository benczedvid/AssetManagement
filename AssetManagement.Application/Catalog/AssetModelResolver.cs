using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;

namespace AssetManagement.Application.Catalog;

/// <summary>
/// Loads the catalog model chosen for an asset and checks that it can be used.
/// </summary>
public sealed class AssetModelResolver
{
    private readonly IAssetCatalogRepository _repository;

    public AssetModelResolver(IAssetCatalogRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    /// <param name="modelId">The chosen model.</param>
    /// <param name="assetType">The category of the asset.</param>
    /// <param name="currentModelId">
    /// The model the asset already has. It may be kept even if it has been archived since.
    /// </param>
    public async Task<AssetModel> ResolveAsync(
        Guid modelId,
        AssetType assetType,
        Guid? currentModelId,
        CancellationToken cancellationToken = default)
    {
        if (modelId == Guid.Empty)
        {
            throw new ArgumentException("The asset model identifier cannot be empty.", nameof(modelId));
        }

        var model = await _repository.GetModelForUpdateAsync(modelId, cancellationToken)
            ?? throw new AssetModelNotFoundException(modelId);

        if (model.AssetType != assetType)
        {
            throw new AssetModelNotSelectableException("A kiválasztott típus másik eszközkategóriához tartozik.");
        }

        if (model.Id != currentModelId && !model.IsSelectable)
        {
            throw new AssetModelNotSelectableException("A kiválasztott típus vagy a gyártója archivált, ezért nem választható.");
        }

        return model;
    }
}
