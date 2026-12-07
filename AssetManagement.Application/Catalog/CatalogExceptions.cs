namespace AssetManagement.Application.Catalog;

public sealed class ManufacturerNotFoundException : Exception
{
    public ManufacturerNotFoundException(Guid id) : base($"The manufacturer '{id}' was not found.")
    {
        ManufacturerId = id;
    }

    public Guid ManufacturerId { get; }
}

public sealed class AssetModelNotFoundException : Exception
{
    public AssetModelNotFoundException(Guid id) : base($"The asset model '{id}' was not found.")
    {
        AssetModelId = id;
    }

    public Guid AssetModelId { get; }
}

/// <summary>
/// A catalog change conflicts with existing data, for example a duplicate name.
/// </summary>
/// <remarks>The message is shown to the user, so it is in Hungarian.</remarks>
public sealed class AssetCatalogConflictException : Exception
{
    public AssetCatalogConflictException(string message) : base(message)
    {
    }
}

/// <summary>
/// The chosen model cannot be used for the asset (archived, or another category).
/// </summary>
/// <remarks>The message is shown to the user, so it is in Hungarian.</remarks>
public sealed class AssetModelNotSelectableException : Exception
{
    public AssetModelNotSelectableException(string message) : base(message)
    {
    }
}
