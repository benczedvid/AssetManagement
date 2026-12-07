using AssetManagement.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures the database mapping for the <see cref="AssetModel"/> catalog entity.
/// </summary>
internal sealed class AssetModelConfiguration : IEntityTypeConfiguration<AssetModel>
{
    public void Configure(EntityTypeBuilder<AssetModel> builder)
    {
        builder.ToTable("AssetModels");

        builder.HasKey(model => model.Id);
        builder.Property(model => model.Id).ValueGeneratedNever();

        builder.Property(model => model.Name)
            .HasMaxLength(AssetModel.NameMaxLength)
            .IsRequired();

        builder.Property(model => model.AssetType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(model => model.IsActive).IsRequired();

        builder.Ignore(model => model.IsSelectable);

        builder.HasOne(model => model.Manufacturer)
            .WithMany()
            .HasForeignKey(model => model.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        builder.HasIndex(model => new { model.ManufacturerId, model.Name })
            .IsUnique()
            .HasDatabaseName("UX_AssetModels_ManufacturerId_Name");

        builder.HasIndex(model => new { model.AssetType, model.ManufacturerId })
            .HasDatabaseName("IX_AssetModels_AssetType_ManufacturerId");
    }
}
