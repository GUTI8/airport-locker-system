using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Rentals;
using LockerSystem.Infrastructure.Persistence.Repositories;
using LockerSystem.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace LockerSystem.Infrastructure.Tests.Persistence;

public class RepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _db;

    public RepositoryTests(PostgresFixture db) => _db = db;

    // Each test uses a different locker size, so tests never affect each other.

    [Fact]
    public async Task Find_available_returns_the_lowest_numbered_free_locker()
    {
        await using var context = _db.CreateContext();
        var repository = new LockerRepository(context);

        var locker = await repository.FindAvailableAsync(LockerSize.Large);

        Assert.Equal(201, locker!.Number);
    }

    [Fact]
    public async Task Find_available_skips_occupied_and_disabled_lockers()
    {
        await using (var setup = _db.CreateContext())
        {
            (await setup.Lockers.SingleAsync(l => l.Number == 101)).Occupy();
            (await setup.Lockers.SingleAsync(l => l.Number == 102)).Disable();
            await setup.SaveChangesAsync();
        }

        await using var context = _db.CreateContext();
        var locker = await new LockerRepository(context).FindAvailableAsync(LockerSize.Oversize);

        Assert.Equal(103, locker!.Number);
    }

    [Fact]
    public async Task Find_available_returns_null_when_every_locker_of_that_size_is_taken()
    {
        await using (var setup = _db.CreateContext())
        {
            var mediums = await setup.Lockers.Where(l => l.Size == LockerSize.Medium).ToListAsync();
            mediums.ForEach(l => l.Disable());
            await setup.SaveChangesAsync();
        }

        await using var context = _db.CreateContext();
        var locker = await new LockerRepository(context).FindAvailableAsync(LockerSize.Medium);

        Assert.Null(locker);
    }

    [Fact]
    public async Task A_saved_rental_can_be_found_as_the_lockers_active_rental()
    {
        var startedAt = new DateTimeOffset(2026, 12, 21, 1, 0, 0, TimeSpan.Zero);

        await using (var setup = _db.CreateContext())
        {
            new RentalRepository(setup).Add(
                new Rental(206, LockerSize.Medium, startedAt, 16m, pinHash: "test-hash"));
            await new EfUnitOfWork(setup).SaveChangesAsync();
        }

        await using var context = _db.CreateContext();
        var rental = await new RentalRepository(context).GetActiveForLockerAsync(206);

        Assert.NotNull(rental);
        Assert.Equal(16m, rental.AmountPaid);
        Assert.Equal(startedAt, rental.StartedAt);
        Assert.Equal("test-hash", rental.PinHash);
    }

    [Fact]
    public async Task A_finished_rental_is_no_longer_active()
    {
        var startedAt = new DateTimeOffset(2026, 12, 21, 1, 0, 0, TimeSpan.Zero);
        var calculator = new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(1)); 

        // 1. Setup: rent 208, finish after 2 hours, save
        await using (var setup = _db.CreateContext())
        {
            var rental = new Rental(208, LockerSize.Small, startedAt, 12m, pinHash: "test-hash");
            rental.Finish(startedAt.AddHours(2), calculator);

            new RentalRepository(setup).Add(rental);
            await new EfUnitOfWork(setup).SaveChangesAsync();
        }

        // 2. Check with a fresh context
        await using var context = _db.CreateContext();
        var active = await new RentalRepository(context).GetActiveForLockerAsync(208);

        // 3. Assert
        Assert.Null(active);
    }
    
    [Fact]
    public async Task Renting_end_to_end_saves_the_locker_and_the_rental_together()
    {
        // The REAL use case, with REAL repositories, a REAL hasher and a REAL database.
        await using (var context = _db.CreateContext())
        {
            var handler = new RentLockerHandler(
                new LockerRepository(context),
                new RentalRepository(context),
                new EfUnitOfWork(context),
                new Pbkdf2PinHasher(iterations: 1_000),
                new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(1)),
                TimeProvider.System);

            var result = await handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));
            Assert.Equal(203, result.LockerNumber);
        }

        // Check what actually reached the database, with a fresh context.
        await using var check = _db.CreateContext();
        var locker = await check.Lockers.SingleAsync(l => l.Number == 203);
        var rental = await new RentalRepository(check).GetActiveForLockerAsync(203);

        Assert.Equal(LockerStatus.Occupied, locker.Status);
        Assert.NotNull(rental);
        Assert.Equal(12m, rental.AmountPaid);
    }
}