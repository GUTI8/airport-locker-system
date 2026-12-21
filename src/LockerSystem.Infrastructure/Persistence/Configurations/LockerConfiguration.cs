using LockerSystem.Domain.Lockers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LockerSystem.Infrastructure.Persistence.Seed;

namespace LockerSystem.Infrastructure.Persistence.Configurations;

public sealed class LockerConfiguration : IEntityTypeConfiguration<Locker>
{
    public void Configure(EntityTypeBuilder<Locker> builder)
    {
        builder.ToTable("lockers");

        // The locker number IS the identity: we choose it, the database doesn't.
        builder.HasKey(l => l.Number);
        builder.Property(l => l.Number).ValueGeneratedNever();

        // Store enums as readable text ("Medium") instead of numbers (1).
        builder.Property(l => l.Size).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);

        // Worked out from Status, so it's not a column.
        builder.Ignore(l => l.IsAvailable);
        
        // The physical wall: loaded by the first migration.
        builder.HasData(LockerWallSeed.Lockers());
    }
}