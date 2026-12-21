using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using LockerSystem.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace LockerSystem.Infrastructure.Tests.Persistence;

public class QueryPatternsTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _db;
    private readonly ITestOutputHelper _output;

    public QueryPatternsTests(PostgresFixture db, ITestOutputHelper output)
    {
        _db = db;
        _output = output;
    }

    [Fact]
    public async Task Change_tracking_saves_changes_without_calling_update()
    {
        // Load, change, save: no "Update" call anywhere.
        await using (var context = _db.CreateContext(logSql: _output.WriteLine))
        {
            var locker = await context.Lockers.SingleAsync(l => l.Number == 205);

            locker.Occupy();
            Assert.Equal(EntityState.Modified, context.Entry(locker).State);

            await context.SaveChangesAsync();   // EF compares to its snapshot and writes an UPDATE
        }

        // A brand-new context proves it really reached the database.
        await using var fresh = _db.CreateContext();
        var reloaded = await fresh.Lockers.AsNoTracking().SingleAsync(l => l.Number == 205);
        Assert.Equal(LockerStatus.Occupied, reloaded.Status);
    }

    [Fact]
    public async Task As_no_tracking_changes_are_never_saved()
    {
        await using var context = _db.CreateContext();
        var locker = await context.Lockers.AsNoTracking().SingleAsync(l => l.Number == 206);

        locker.Disable();
        var rowsSaved = await context.SaveChangesAsync();

        Assert.Equal(0, rowsSaved);                                      // nothing written
        Assert.Equal(EntityState.Detached, context.Entry(locker).State); // EF isn't watching it
    }

    [Fact]
    public async Task N_plus_1_sends_37_queries_where_one_would_do()
    {
        await AddSomeRentalsAsync();
        var counter = new QueryCounter();
        await using var context = _db.CreateContext(counter);

        // ❌ The N+1 way: 1 query for the lockers, then 1 more PER locker.
        var lockers = await context.Lockers.AsNoTracking().ToListAsync();
        foreach (var locker in lockers)
        {
            await context.Rentals.CountAsync(r => r.LockerNumber == locker.Number);
        }
        Assert.Equal(1 + 36, counter.Count);

        counter.Reset();

        // ✅ The right way: ONE query, the database counts everything.
        var summary = await context.Lockers
            .Select(l => new
            {
                l.Number,
                RentalCount = context.Rentals.Count(r => r.LockerNumber == l.Number)
            })
            .ToListAsync();

        Assert.Equal(1, counter.Count);
        Assert.Equal(36, summary.Count);
    }

    [Fact]
    public async Task The_wall_query_returns_36_tiles_in_wall_order()
    {
        await using var context = _db.CreateContext(logSql: _output.WriteLine);
        var queries = new LockerWallQueries(context);

        var wall = await queries.GetWallAsync();

        Assert.Equal(36, wall.Count);
        Assert.Equal(101, wall[0].Number);
        Assert.Equal(228, wall[^1].Number);   // ^1 means "the last item"
    }
    
    [Fact]
    public async Task Occupying_a_small_locker_lowers_small_availability_by_one()
    {
        // 1. BEFORE: how many Small lockers are available?
        int before;
        await using (var context = _db.CreateContext())
        {
            
            var availability = await new LockerWallQueries(context).GetAvailabilityAsync();
            before = availability.Single(a => a.Size == LockerSize.Small).Available;
        }

        // 2. ACT: occupy locker 207 (a Small one) and save
        await using (var context = _db.CreateContext())
        {
            var locker = await context.Lockers.SingleAsync(l => l.Number == 207);
            locker.Occupy();
            await context.SaveChangesAsync();
        }

        // 3. AFTER: read availability again, in a fresh context
        await using var fresh = _db.CreateContext();
        var after = (await new LockerWallQueries(fresh).GetAvailabilityAsync())
            .Single(a => a.Size == LockerSize.Small).Available;
        
        // 4. ASSERT
        Assert.Equal(before -1, after);
    }
    

    private async Task AddSomeRentalsAsync()
    {
        await using var context = _db.CreateContext();
        var now = DateTimeOffset.UtcNow;

        context.Rentals.AddRange(
            new Rental(201, LockerSize.Large, now, 20m, pinHash: "test-hash"),
            new Rental(201, LockerSize.Large, now, 20m, pinHash: "test-hash"),
            new Rental(203, LockerSize.Small, now, 12m, pinHash: "test-hash"));

        await context.SaveChangesAsync();
    }
}