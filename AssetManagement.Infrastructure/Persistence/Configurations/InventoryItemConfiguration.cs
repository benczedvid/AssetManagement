using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("InventoryItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.AssetName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(item => item.AssetType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(item => item.Manufacturer)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(item => item.Model)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(item => item.SerialNumber)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(item => item.AssetStatusAtStart)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(item => item.Result)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(item => item.CheckedByUserName)
            .HasMaxLength(250);

        builder.Property(item => item.Note)
            .HasMaxLength(InventoryItem.NoteMaxLength);

        builder.Ignore(item => item.IsMissingBySubmission);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(item => item.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => new { item.InventoryId, item.AssetId })
            .IsUnique();
    }
}
