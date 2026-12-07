using AssetManagement.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures the database mapping for the <see cref="Manufacturer"/> catalog entity.
/// </summary>
internal sealed class ManufacturerConfiguration : IEntityTypeConfiguration<Manufacturer>
{
    public void Configure(EntityTypeBuilder<Manufacturer> builder)
    {
        builder.ToTable("Manufacturers");

        builder.HasKey(manufacturer => manufacturer.Id);
        builder.Property(manufacturer => manufacturer.Id).ValueGeneratedNever();

        builder.Property(manufacturer => manufacturer.Name)
            .HasMaxLength(Manufacturer.NameMaxLength)
            .IsRequired();

        builder.Property(manufacturer => manufacturer.IsActive).IsRequired();

        // The default SQL Server collation is case-insensitive, so "HP" and "Hp" collide.
        builder.HasIndex(manufacturer => manufacturer.Name)
            .IsUnique()
            .HasDatabaseName("UX_Manufacturers_Name");
    }
}
