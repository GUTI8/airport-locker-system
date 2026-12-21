using LockerSystem.Application.Rentals;
using LockerSystem.Application.Tests.Fakes;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Tests.Rentals;

public class RentLockerHandlerTests
{
    // 10:00 am UTC on 21 Dec 2026, frozen
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryLockerRepository _lockers = new();
    private readonly InMemoryRentalRepository _rentals = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePinHasher _hasher = new();
    private readonly RentLockerHandler _handler;

    public RentLockerHandlerTests()
    {
        // A small wall: two Small lockers and one Medium.
        _lockers.Lockers.AddRange([
            new Locker(203, LockerSize.Small),
            new Locker(204, LockerSize.Small),
            new Locker(202, LockerSize.Medium)
        ]);

        _handler = new RentLockerHandler(
            _lockers, _rentals, _unitOfWork, _hasher,
            new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(1)),
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Renting_gives_the_lowest_numbered_free_locker_of_that_size()
    {
        var result = await _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));

        Assert.Equal(203, result.LockerNumber);
    }

    [Fact]
    public async Task Renting_charges_one_day_up_front()
    {
        var result = await _handler.HandleAsync(new RentLockerCommand(LockerSize.Medium, "482913"));

        Assert.Equal(16m, result.AmountCharged);
        Assert.Equal(16m, _rentals.Rentals.Single().AmountPaid);
    }

    [Fact]
    public async Task The_rented_locker_becomes_occupied()
    {
        await _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));

        Assert.Equal(LockerStatus.Occupied, _lockers.Lockers.Single(l => l.Number == 203).Status);
    }

    [Fact]
    public async Task The_pin_is_stored_hashed_never_as_typed()
    {
        await _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));

        var rental = _rentals.Rentals.Single();
        Assert.NotEqual("482913", rental.PinHash);
        Assert.Equal(_hasher.Hash(new Pin("482913")), rental.PinHash);
    }

    [Fact]
    public async Task Everything_is_saved_exactly_once()
    {
        await _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));

        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task When_no_locker_of_that_size_is_free_nothing_is_saved()
    {
        await Assert.ThrowsAsync<NoLockerAvailableException>(
            () => _handler.HandleAsync(new RentLockerCommand(LockerSize.Oversize, "482913")));

        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Empty(_rentals.Rentals);
    }

    [Fact]
    public async Task An_invalid_pin_is_rejected_before_any_locker_is_taken()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "12ab")));

        Assert.All(_lockers.Lockers, l => Assert.True(l.IsAvailable));
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task The_rental_is_paid_until_24_hours_after_renting()
    {
        // Act: rent a locker (any size, any valid PIN)
        var result = await _handler.HandleAsync(new RentLockerCommand(LockerSize.Small, "482913"));

        // Assert: paid until 24 hours after "Now"
        Assert.Equal(Now.AddHours(24), result.PaidUntil);
    }
}