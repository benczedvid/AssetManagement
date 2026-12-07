using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Catalog;

/// <summary>Creates or renames a manufacturer.</summary>
public sealed record SaveManufacturerRequest(string Name);

/// <summary>Creates a model.</summary>
public sealed record CreateAssetModelRequest(Guid ManufacturerId, AssetType AssetType, string Name);

/// <summary>Renames a model or moves it to another category.</summary>
/// <remarks>The category can only change while no asset uses the model.</remarks>
public sealed record UpdateAssetModelRequest(AssetType AssetType, string Name);
