using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Catalog;

namespace AssetManagement.Application.Catalog;

/// <summary>
/// Changes the asset catalog. Only the application administrator may call it.
/// </summary>
/// <remarks>
/// Items are never deleted, only archived. Renaming a manufacturer or a model also updates
/// the names stored on the assets that use it.
/// </remarks>
public sealed class AssetCatalogCommandHandler
{
    private readonly IAssetCatalogRepository _repository;

    public AssetCatalogCommandHandler(IAssetCatalogRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<ManufacturerSummary> CreateManufacturerAsync(
        SaveManufacturerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var manufacturer = Manufacturer.Create(request.Name);
        await EnsureManufacturerNameIsFreeAsync(manufacturer.Name, null, cancellationToken);

        await _repository.AddManufacturerAsync(manufacturer, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return await GetManufacturerSummaryAsync(manufacturer.Id, cancellationToken);
    }

    public async Task<ManufacturerSummary> RenameManufacturerAsync(
        Guid id,
        SaveManufacturerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var manufacturer = await LoadManufacturerAsync(id, cancellationToken);
        var oldName = manufacturer.Name;

        manufacturer.Rename(request.Name);
        await EnsureManufacturerNameIsFreeAsync(manufacturer.Name, id, cancellationToken);

        if (string.Equals(oldName, manufacturer.Name, StringComparison.Ordinal))
        {
            return await GetManufacturerSummaryAsync(id, cancellationToken);
        }

        await _repository.SaveChangesAndRefreshAssetNamesAsync(manufacturerId: id, modelId: null, cancellationToken);

        return await GetManufacturerSummaryAsync(id, cancellationToken);
    }

    public async Task<ManufacturerSummary> SetManufacturerActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var manufacturer = await LoadManufacturerAsync(id, cancellationToken);

        if (isActive)
        {
            manufacturer.Restore();
        }
        else
        {
            manufacturer.Archive();
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return await GetManufacturerSummaryAsync(id, cancellationToken);
    }

    public async Task<AssetModelSummary> CreateModelAsync(
        CreateAssetModelRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var manufacturer = await LoadManufacturerAsync(request.ManufacturerId, cancellationToken);

        if (!manufacturer.IsActive)
        {
            throw new AssetCatalogConflictException("Archivált gyártóhoz nem vehető fel új típus.");
        }

        var model = AssetModel.Create(manufacturer, request.AssetType, request.Name);
        await EnsureModelNameIsFreeAsync(manufacturer, model.Name, null, cancellationToken);

        await _repository.AddModelAsync(model, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return await GetModelSummaryAsync(model.Id, cancellationToken);
    }

    public async Task<AssetModelSummary> UpdateModelAsync(
        Guid id,
        UpdateAssetModelRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var model = await LoadModelAsync(id, cancellationToken);
        var oldName = model.Name;

        if (model.AssetType != request.AssetType)
        {
            var assetCount = await _repository.CountAssetsOfModelAsync(id, cancellationToken);

            if (assetCount > 0)
            {
                throw new AssetCatalogConflictException(
                    $"A típus kategóriája nem módosítható, mert {assetCount} eszköz használja.");
            }

            model.ChangeAssetType(request.AssetType);
        }

        model.Rename(request.Name);
        await EnsureModelNameIsFreeAsync(model.Manufacturer, model.Name, id, cancellationToken);

        if (string.Equals(oldName, model.Name, StringComparison.Ordinal))
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        else
        {
            await _repository.SaveChangesAndRefreshAssetNamesAsync(manufacturerId: null, modelId: id, cancellationToken);
        }

        return await GetModelSummaryAsync(id, cancellationToken);
    }

    public async Task<AssetModelSummary> SetModelActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var model = await LoadModelAsync(id, cancellationToken);

        if (isActive)
        {
            model.Restore();
        }
        else
        {
            model.Archive();
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return await GetModelSummaryAsync(id, cancellationToken);
    }

    private async Task<Manufacturer> LoadManufacturerAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _repository.GetManufacturerForUpdateAsync(id, cancellationToken)
            ?? throw new ManufacturerNotFoundException(id);
    }

    private async Task<AssetModel> LoadModelAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _repository.GetModelForUpdateAsync(id, cancellationToken)
            ?? throw new AssetModelNotFoundException(id);
    }

    private async Task EnsureManufacturerNameIsFreeAsync(string name, Guid? excludedId, CancellationToken cancellationToken)
    {
        if (await _repository.ManufacturerNameExistsAsync(name, excludedId, cancellationToken))
        {
            throw new AssetCatalogConflictException($"Már létezik „{name}” nevű gyártó.");
        }
    }

    private async Task EnsureModelNameIsFreeAsync(Manufacturer manufacturer, string name, Guid? excludedId, CancellationToken cancellationToken)
    {
        if (await _repository.ModelNameExistsAsync(manufacturer.Id, name, excludedId, cancellationToken))
        {
            throw new AssetCatalogConflictException($"A(z) {manufacturer.Name} gyártónak már van „{name}” nevű típusa.");
        }
    }

    private async Task<ManufacturerSummary> GetManufacturerSummaryAsync(Guid id, CancellationToken cancellationToken)
    {
        var manufacturers = await _repository.GetManufacturersAsync(null, selectableOnly: false, cancellationToken);
        return manufacturers.Single(manufacturer => manufacturer.Id == id);
    }

    private async Task<AssetModelSummary> GetModelSummaryAsync(Guid id, CancellationToken cancellationToken)
    {
        var model = await _repository.GetModelForUpdateAsync(id, cancellationToken)
            ?? throw new AssetModelNotFoundException(id);
        var models = await _repository.GetModelsAsync(null, model.ManufacturerId, selectableOnly: false, cancellationToken);
        return models.Single(item => item.Id == id);
    }
}
