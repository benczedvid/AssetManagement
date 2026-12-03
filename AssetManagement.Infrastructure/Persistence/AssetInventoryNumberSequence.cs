using AssetManagement.Domain.Entities.Assets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace AssetManagement.Infrastructure.Persistence;

/// <summary>
/// Configures how the <see cref="Asset.InventoryNumber"/> value is generated.
/// </summary>
/// <remarks>
/// On SQL Server a database sequence assigns the number in the INSERT statement itself,
/// so concurrent requests can never receive the same value. Providers without sequence
/// support (the SQLite databases used by the tests) fall back to an in-process
/// max + 1 generator, which is only intended for single-connection test databases.
/// </remarks>
internal static class AssetInventoryNumberSequence
{
    public const string Name = "AssetInventoryNumbers";
    public const string Schema = "dbo";
    public const string QualifiedName = Schema + "." + Name;

    public static void Configure(ModelBuilder modelBuilder, bool isSqlServer)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        if (isSqlServer)
        {
            modelBuilder.HasSequence<int>(Name, Schema)
                .StartsAt(1)
                .IncrementsBy(1);

            return;
        }

        modelBuilder.Entity<Asset>()
            .Property(asset => asset.InventoryNumber)
            .HasDefaultValueSql(null)
            .HasValueGenerator<MaxPlusOneInventoryNumberGenerator>();
    }

    /// <summary>
    /// Max + 1 generator for database providers without sequence support.
    /// Not safe for concurrent writers; production uses the SQL Server sequence.
    /// </summary>
    internal sealed class MaxPlusOneInventoryNumberGenerator : ValueGenerator<int>
    {
        public override bool GeneratesTemporaryValues => false;

        public override int Next(EntityEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);

            var context = entry.Context;

            var persistedMaximum = context.Set<Asset>()
                .AsNoTracking()
                .Max(asset => (int?)asset.InventoryNumber) ?? 0;

            var trackedMaximum = context.ChangeTracker
                .Entries<Asset>()
                .Select(trackedEntry => trackedEntry.Entity.InventoryNumber)
                .DefaultIfEmpty(0)
                .Max();

            return Math.Max(persistedMaximum, trackedMaximum) + 1;
        }
    }
}
