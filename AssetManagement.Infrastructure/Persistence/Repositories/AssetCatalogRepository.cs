using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class AssetCatalogRepository : IAssetCatalogRepository
{
    private readonly AppDbContext _dbContext;

    public AssetCatalogRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task AddManufacturerAsync(Manufacturer manufacturer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manufacturer);
        await _dbContext.Manufacturers.AddAsync(manufacturer, cancellationToken);
    }

    public async Task AddModelAsync(AssetModel model, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        await _dbContext.AssetModels.AddAsync(model, cancellationToken);
    }

    public Task<Manufacturer?> GetManufacturerForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Manufacturers.SingleOrDefaultAsync(manufacturer => manufacturer.Id == id, cancellationToken);
    }

    public Task<AssetModel?> GetModelForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.AssetModels
            .Include(model => model.Manufacturer)
            .SingleOrDefaultAsync(model => model.Id == id, cancellationToken);
    }

    public Task<bool> ManufacturerNameExistsAsync(string name, Guid? excludedId, CancellationToken cancellationToken = default)
    {
        var upperName = name.ToUpperInvariant();

        return _dbContext.Manufacturers.AnyAsync(
            manufacturer => manufacturer.Name.ToUpper() == upperName &&
                (excludedId == null || manufacturer.Id != excludedId),
            cancellationToken);
    }

    public Task<bool> ModelNameExistsAsync(Guid manufacturerId, string name, Guid? excludedId, CancellationToken cancellationToken = default)
    {
        var upperName = name.ToUpperInvariant();

        return _dbContext.AssetModels.AnyAsync(
            model => model.ManufacturerId == manufacturerId &&
                model.Name.ToUpper() == upperName &&
                (excludedId == null || model.Id != excludedId),
            cancellationToken);
    }

    public Task<int> CountAssetsOfModelAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Assets.CountAsync(asset => asset.AssetModelId == modelId, cancellationToken);
    }

    public async Task<IReadOnlyList<ManufacturerSummary>> GetManufacturersAsync(
        AssetType? assetType,
        bool selectableOnly,
        CancellationToken cancellationToken = default)
    {
        var manufacturers = _dbContext.Manufacturers.AsNoTracking();

        if (selectableOnly)
        {
            manufacturers = manufacturers.Where(manufacturer => manufacturer.IsActive);
        }

        if (assetType is not null || selectableOnly)
        {
            manufacturers = manufacturers.Where(manufacturer => _dbContext.AssetModels.Any(model =>
                model.ManufacturerId == manufacturer.Id &&
                (assetType == null || model.AssetType == assetType) &&
                (!selectableOnly || model.IsActive)));
        }

        return await manufacturers
            .OrderBy(manufacturer => manufacturer.Name)
            .Select(manufacturer => new ManufacturerSummary(
                manufacturer.Id,
                manufacturer.Name,
                manufacturer.IsActive,
                _dbContext.AssetModels.Count(model => model.ManufacturerId == manufacturer.Id),
                _dbContext.Assets.Count(asset => asset.AssetModel != null && asset.AssetModel.ManufacturerId == manufacturer.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssetModelSummary>> GetModelsAsync(
        AssetType? assetType,
        Guid? manufacturerId,
        bool selectableOnly,
        CancellationToken cancellationToken = default)
    {
        var models = _dbContext.AssetModels.AsNoTracking();

        if (assetType is not null)
        {
            models = models.Where(model => model.AssetType == assetType);
        }

        if (manufacturerId is not null)
        {
            models = models.Where(model => model.ManufacturerId == manufacturerId);
        }

        if (selectableOnly)
        {
            models = models.Where(model => model.IsActive && model.Manufacturer.IsActive);
        }

        return await models
            .OrderBy(model => model.Manufacturer.Name)
            .ThenBy(model => model.Name)
            .Select(model => new AssetModelSummary(
                model.Id,
                model.ManufacturerId,
                model.Manufacturer.Name,
                model.Manufacturer.IsActive,
                model.AssetType,
                model.Name,
                model.IsActive,
                _dbContext.Assets.Count(asset => asset.AssetModelId == model.Id)))
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAndRefreshAssetNamesAsync(
        Guid? manufacturerId,
        Guid? modelId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (manufacturerId is not null)
        {
            var name = await _dbContext.Manufacturers
                .Where(manufacturer => manufacturer.Id == manufacturerId)
                .Select(manufacturer => manufacturer.Name)
                .SingleAsync(cancellationToken);

            await _dbContext.Assets
                .Where(asset => asset.AssetModel != null && asset.AssetModel.ManufacturerId == manufacturerId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(asset => asset.Manufacturer, name), cancellationToken);
        }

        if (modelId is not null)
        {
            var name = await _dbContext.AssetModels
                .Where(model => model.Id == modelId)
                .Select(model => model.Name)
                .SingleAsync(cancellationToken);

            await _dbContext.Assets
                .Where(asset => asset.AssetModelId == modelId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(asset => asset.Model, name), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
