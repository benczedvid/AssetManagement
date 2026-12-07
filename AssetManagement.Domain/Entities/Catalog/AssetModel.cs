using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Domain.Entities.Catalog;

/// <summary>
/// A model (type) in the asset catalog, for example the HP EliteBook 840 G10 notebook.
/// </summary>
/// <remarks>
/// A model belongs to exactly one manufacturer and one asset category, and its name is
/// unique within its manufacturer. It is never deleted, only archived: an archived model
/// stays on existing assets but cannot be picked for a new one.
/// </remarks>
public sealed class AssetModel
{
    public const int NameMaxLength = 200;

    public Guid Id { get; private set; }

    public Guid ManufacturerId { get; private set; }

    public Manufacturer Manufacturer { get; private set; } = null!;

    public AssetType AssetType { get; private set; }

    public string Name { get; private set; } = null!;

    public bool IsActive { get; private set; }

    private AssetModel()
    {
    }

    private AssetModel(Guid id, Manufacturer manufacturer, AssetType assetType, string name)
    {
        Id = id;
        ManufacturerId = manufacturer.Id;
        Manufacturer = manufacturer;
        AssetType = assetType;
        Name = name;
        IsActive = true;
    }

    public static AssetModel Create(Manufacturer manufacturer, AssetType assetType, string name)
    {
        ArgumentNullException.ThrowIfNull(manufacturer);
        ValidateAssetType(assetType);

        return new AssetModel(
            Guid.NewGuid(),
            manufacturer,
            assetType,
            CatalogName.Normalize(name, NameMaxLength, nameof(name)));
    }

    /// <summary>
    /// Whether the model can be picked for an asset: the model and its manufacturer are both active.
    /// </summary>
    /// <remarks>The <see cref="Manufacturer"/> navigation must be loaded.</remarks>
    public bool IsSelectable => IsActive && Manufacturer.IsActive;

    public void Rename(string name)
    {
        Name = CatalogName.Normalize(name, NameMaxLength, nameof(name));
    }

    /// <summary>
    /// Moves the model to another asset category. The caller must make sure no asset uses the model.
    /// </summary>
    public void ChangeAssetType(AssetType assetType)
    {
        ValidateAssetType(assetType);
        AssetType = assetType;
    }

    public void Archive()
    {
        IsActive = false;
    }

    public void Restore()
    {
        IsActive = true;
    }

    private static void ValidateAssetType(AssetType assetType)
    {
        if (assetType == AssetType.Unknown || !Enum.IsDefined(assetType))
        {
            throw new ArgumentOutOfRangeException(nameof(assetType), assetType, "A valid asset type must be specified.");
        }
    }
}
