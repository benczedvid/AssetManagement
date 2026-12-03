using AssetManagement.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations
{
    public sealed class EntraUserSyncStateConfiguration
        : IEntityTypeConfiguration<EntraUserSyncState>
    {
        public void Configure(EntityTypeBuilder<EntraUserSyncState> builder)
        {
            builder.ToTable("EntraUserSyncStates");

            builder.HasKey(state => state.Scope);
            builder.Property(state => state.Scope).HasMaxLength(50).ValueGeneratedNever();
            builder.Property(state => state.DeltaLink).HasMaxLength(4000);
            builder.Property(state => state.LastFullSynchronizationAtUtc);
            builder.Property(state => state.LastSynchronizationAtUtc);
        }
    }
}
