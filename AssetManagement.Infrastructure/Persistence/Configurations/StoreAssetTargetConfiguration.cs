using AssetManagement.Domain.Entities.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class StoreAssetTargetConfiguration : IEntityTypeConfiguration<StoreAssetTarget>
{
    public void Configure(EntityTypeBuilder<StoreAssetTarget> builder)
    {
        builder.ToTable("StoreAssetTargets", table =>
        {
            table.HasCheckConstraint("CK_StoreAssetTargets_TargetCount", "[TargetCount] >= 0");
        });

        builder.HasKey(target => target.Id);

        builder.Property(target => target.Id)
            .ValueGeneratedNever();

        builder.Property(target => target.AssetType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(target => target.TargetCount)
            .IsRequired();

        builder.HasOne(target => target.Store)
            .WithMany()
            .HasForeignKey(target => target.StoreId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(target => new { target.StoreId, target.AssetType })
            .IsUnique();
    }
}
