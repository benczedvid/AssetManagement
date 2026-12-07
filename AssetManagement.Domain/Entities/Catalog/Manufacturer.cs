namespace AssetManagement.Domain.Entities.Catalog;

/// <summary>
/// A manufacturer in the asset catalog (for example HP or Dell).
/// </summary>
/// <remarks>
/// A manufacturer is never deleted, only archived. An archived manufacturer stays on
/// existing assets, but neither it nor any of its models can be picked for a new asset.
/// The asset categories a manufacturer appears in follow from its models.
/// </remarks>
public sealed class Manufacturer
{
    public const int NameMaxLength = 200;

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public bool IsActive { get; private set; }

    private Manufacturer()
    {
    }

    private Manufacturer(Guid id, string name)
    {
        Id = id;
        Name = name;
        IsActive = true;
    }

    public static Manufacturer Create(string name)
    {
        return new Manufacturer(Guid.NewGuid(), CatalogName.Normalize(name, NameMaxLength, nameof(name)));
    }

    public void Rename(string name)
    {
        Name = CatalogName.Normalize(name, NameMaxLength, nameof(name));
    }

    public void Archive()
    {
        IsActive = false;
    }

    public void Restore()
    {
        IsActive = true;
    }
}
