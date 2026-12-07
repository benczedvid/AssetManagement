using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Catalog;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.WebApi.IntegrationTests.Infrastructure;

/// <summary>
/// Seeds manufacturers and models of the asset catalog.
/// </summary>
internal static class CatalogSeeder
{
    public static async Task<AssetModel> SeedModelAsync(
        AssetManagementWebApplicationFactory factory,
        string manufacturerName,
        string modelName,
        AssetType assetType,
        bool isActive = true)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var manufacturer = await dbContext.Manufacturers.SingleOrDefaultAsync(item => item.Name == manufacturerName);

        if (manufacturer is null)
        {
            manufacturer = Manufacturer.Create(manufacturerName);
            await dbContext.Manufacturers.AddAsync(manufacturer);
        }

        var model = AssetModel.Create(manufacturer, assetType, modelName);

        if (!isActive)
        {
            model.Archive();
        }

        await dbContext.AssetModels.AddAsync(model);
        await dbContext.SaveChangesAsync();

        return model;
    }
}
