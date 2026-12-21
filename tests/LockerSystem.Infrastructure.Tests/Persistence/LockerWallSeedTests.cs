using System.Net.Security;
using LockerSystem.Domain.Lockers;
using LockerSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace LockerSystem.Infrastructure.Tests.Persistence;

public class LockerWallSeedTests
{
    [Fact]
    public void The_wall_has_36_lockers()
    {
        Assert.Equal(36, SeededLockers().Count);
    }

    [Fact]
    public void Every_locker_number_is_unique()
    {
        var numbers = SeededLockers().Select(l => (int)l["Number"]!).ToList();

        Assert.Equal(numbers.Count, numbers.Distinct().Count());
    }

    [Fact]
    public void The_oversize_zone_has_8_lockers_numbered_101_to_108()
    {
        var oversize = SeededLockers()
            .Where(l => (LockerSize)l["Size"]! == LockerSize.Oversize)
            .Select(l => (int)l["Number"]!)
            .OrderBy(n => n)
            .ToList();

        Assert.Equal(Enumerable.Range(101, 8), oversize);
    }
    
    [Fact]
    public void Every_locker_on_the_wall_starts_available()
    {
        var lockers = SeededLockers();

        Assert.All(lockers, locker =>
            Assert.Equal(LockerStatus.Available, (LockerStatus)locker["Status"]!));
    }
    

    // Reads the seed data from EF Core's full design-time model, exactly as migrations see it.
    private static List<IDictionary<string, object?>> SeededLockers()
    {
        var options = new DbContextOptionsBuilder<LockerSystemDbContext>()
            .UseNpgsql("Host=not-used")
            .Options;
        using var context = new LockerSystemDbContext(options);

        return context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(Locker))!
            .GetSeedData()
            .ToList();
    }
}