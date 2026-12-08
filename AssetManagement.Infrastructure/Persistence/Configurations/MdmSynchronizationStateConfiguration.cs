using AssetManagement.Domain.Entities.Mdm;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class MdmSynchronizationStateConfiguration : IEntityTypeConfiguration<MdmSynchronizationState>
{
    public void Configure(EntityTypeBuilder<MdmSynchronizationState> builder)
    {
        builder.ToTable("MdmSynchronizationStates");

        builder.HasKey(state => state.Provider);
        builder.Property(state => state.Provider)
            .HasMaxLength(MdmSynchronizationState.MaximumProviderLength)
            .ValueGeneratedNever();

        builder.Property(state => state.LastRunStartedBy).HasMaxLength(MdmSynchronizationState.MaximumUserNameLength);
        builder.Property(state => state.LastErrorMessage).HasMaxLength(MdmSynchronizationState.MaximumMessageLength);
    }
}
