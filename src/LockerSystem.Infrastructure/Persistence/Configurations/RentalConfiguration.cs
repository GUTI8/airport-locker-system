using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LockerSystem.Infrastructure.Persistence.Configurations;

public sealed class RentalConfiguration : IEntityTypeConfiguration<Rental>
{
    public void Configure(EntityTypeBuilder<Rental> builder)
    {
        builder.ToTable("rentals");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();   // we create the Guid ourselves

        // Read-only properties ({ get; }) must be listed so EF knows to store them.
        builder.Property(r => r.LockerNumber);
        builder.Property(r => r.StartedAt);
        builder.Property(r => r.Size).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.PinHash).HasMaxLength(200);

        builder.Property(r => r.AmountPaid).HasPrecision(10, 2);   // up to 99,999,999.99
        builder.Property(r => r.EndedAt);
        builder.Property(r => r.FailedPinAttempts);

        // Worked out from other values, so they're not columns.
        builder.Ignore(r => r.IsActive);
        builder.Ignore(r => r.IsPinBlocked);
        builder.Ignore(r => r.PinAttemptsLeft);

        // Each rental belongs to one locker; a locker has many rentals over time.
        builder.HasOne<Locker>()
            .WithMany()
            .HasForeignKey(r => r.LockerNumber)
            .OnDelete(DeleteBehavior.Restrict);   // never delete rental history with a locker

        builder.HasIndex(r => r.LockerNumber);
    }
}