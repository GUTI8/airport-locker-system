using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using Microsoft.EntityFrameworkCore;

namespace LockerSystem.Infrastructure.Persistence;

/// <summary>
/// Our session with the PostgreSQL database.
/// </summary>
public sealed class LockerSystemDbContext : DbContext
{
    public LockerSystemDbContext(DbContextOptions<LockerSystemDbContext> options)
        : base(options)
    {
    }

    public DbSet<Locker> Lockers => Set<Locker>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Load every mapping class (like LockerConfiguration) in this project.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LockerSystemDbContext).Assembly);
    }
}