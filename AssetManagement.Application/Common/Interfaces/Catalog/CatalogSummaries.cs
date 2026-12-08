using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Common.Interfaces.Catalog;

/// <summary>
/// A manufacturer of the asset catalog with its usage counts.
/// </summary>
/// <param name="Id">The ID of the manufacturer.</param>
/// <param name="Name">The name of the manufacturer.</param>
/// <param name="IsActive">Indicates whether the manufacturer is active.</param>
/// <param name="ModelCount">The number of models of the manufacturer, archived ones included.</param>
/// <param name="AssetCount">The number of assets that use a model of the manufacturer.</param>
public sealed record ManufacturerSummary(
    Guid Id,
    string Name,
    bool IsActive,
    int ModelCount,
    int AssetCount);

/// <summary>
/// A model of the asset catalog with its manufacturer and usage count.
/// </summary>
/// <param name="Id">The ID of the model.</param>
/// <param name="ManufacturerId">The ID of the manufacturer.</param>
/// <param name="ManufacturerName">The name of the manufacturer.</param>
/// <param name="ManufacturerIsActive">Indicates whether the manufacturer is active.</param>
/// <param name="AssetType">The type of the asset.</param>
/// <param name="Name">The name of the model.</param>
/// <param name="IsActive">Indicates whether the model is active.</param>
/// <param name="AssetCount">The number of assets that use the model.</param>
public sealed record AssetModelSummary(
    Guid Id,
    Guid ManufacturerId,
    string ManufacturerName,
    bool ManufacturerIsActive,
    AssetType AssetType,
    string Name,
    bool IsActive,
    int AssetCount);
