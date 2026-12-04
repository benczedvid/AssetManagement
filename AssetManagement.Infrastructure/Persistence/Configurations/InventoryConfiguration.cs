using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("Inventories");

        builder.HasKey(inventory => inventory.Id);

        builder.Property(inventory => inventory.Id)
            .ValueGeneratedNever();

        builder.Property(inventory => inventory.Code)
            .HasMaxLength(Inventory.CodeMaxLength)
            .IsRequired();

        builder.HasIndex(inventory => inventory.Code)
            .IsUnique();

        builder.Property(inventory => inventory.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(inventory => inventory.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // The categories are stored as a comma separated list of the enum names, e.g. "Notebook,PDT".
        builder.Property(inventory => inventory.AssetTypes)
            .HasConversion(
                types => string.Join(',', types),
                value => ParseAssetTypes(value),
                new ValueComparer<IReadOnlyList<AssetType>>(
                    (left, right) => left!.SequenceEqual(right!),
                    types => types.Aggregate(0, (hash, type) => HashCode.Combine(hash, type)),
                    types => types.ToArray()))
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(inventory => inventory.DueDate)
            .IsRequired();

        builder.Property(inventory => inventory.Note)
            .HasMaxLength(Inventory.NoteMaxLength);

        builder.Property(inventory => inventory.CreatedByUserName)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(inventory => inventory.SubmittedByUserName)
            .HasMaxLength(250);

        builder.Property(inventory => inventory.ClosedByUserName)
            .HasMaxLength(250);

        builder.Property(inventory => inventory.ConcurrencyStamp)
            .IsConcurrencyToken();

        builder.HasOne(inventory => inventory.Store)
            .WithMany()
            .HasForeignKey(inventory => inventory.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        // At most one open (in progress or submitted) inventory per store.
        builder.HasIndex(inventory => inventory.StoreId)
            .IsUnique()
            .HasFilter("[Status] IN ('InProgress', 'Submitted')")
            .HasDatabaseName("UX_Inventories_StoreId_Open");

        builder.HasIndex(inventory => new { inventory.Status, inventory.DueDate });

        builder.HasMany(inventory => inventory.Items)
            .WithOne()
            .HasForeignKey(item => item.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(inventory => inventory.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasField("_items");
    }

    private static IReadOnlyList<AssetType> ParseAssetTypes(string value)
    {
        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Enum.Parse<AssetType>)
            .ToArray();
    }
}
