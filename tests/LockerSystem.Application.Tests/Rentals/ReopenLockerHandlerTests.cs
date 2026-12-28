using LockerSystem.Application.Rentals;
using LockerSystem.Application.Tests.Fakes;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Tests.Rentals;

public class ReopenLockerHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
    private const string CorrectPin = "482913";
    private const string WrongPin = "111111";

    private readonly InMemoryLockerRepository _lockers = new();
    private readonly InMemoryRentalRepository _rentals = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePinHasher _hasher = new();
    private readonly Locker _locker214;
    private readonly ReopenLockerHandler _handler;

    public ReopenLockerHandlerTests()
    {
        _locker214 = new Locker(214, LockerSize.Medium);
        _locker214.Occupy();
        _lockers.Lockers.Add(_locker214);

        _handler = new ReopenLockerHandler(
            new RentalAccessChecker(_lockers, _rentals, _hasher),
            _unitOfWork,
            new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(1)),
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task The_correct_pin_is_accepted_and_shows_what_is_owed()
    {
        AddRentalStarted(ago: TimeSpan.FromDays(4));   // 4 days in a Medium locker: owes $48

        var result = await _handler.HandleAsync(new ReopenLockerCommand(214, CorrectPin));

        Assert.Equal(AccessStatus.Granted, result.Status);
        Assert.Equal(48m, result.AmountOwed);
    }

    [Fact]
    public async Task A_wrong_pin_reports_the_attempts_left_and_is_saved()
    {
        AddRentalStarted(ago: TimeSpan.FromHours(2));

        var result = await _handler.HandleAsync(new ReopenLockerCommand(214, WrongPin));

        Assert.Equal(AccessStatus.WrongPin, result.Status);
        Assert.Equal(2, result.AttemptsLeft);
        Assert.Equal(1, _unitOfWork.SaveCount);   // the failed attempt is remembered
    }

    [Fact]
    public async Task The_third_wrong_pin_blocks_the_locker()
    {
        AddRentalStarted(ago: TimeSpan.FromHours(2));

        await _handler.HandleAsync(new ReopenLockerCommand(214, WrongPin));
        await _handler.HandleAsync(new ReopenLockerCommand(214, WrongPin));
        var third = await _handler.HandleAsync(new ReopenLockerCommand(214, WrongPin));

        Assert.Equal(AccessStatus.Blocked, third.Status);
        Assert.Equal(LockerStatus.Blocked, _locker214.Status);
    }

    [Fact]
    public async Task A_blocked_locker_refuses_even_the_correct_pin()
    {
        AddRentalStarted(ago: TimeSpan.FromHours(2));
        for (var i = 0; i < Rental.MaxPinAttempts; i++)
        {
            await _handler.HandleAsync(new ReopenLockerCommand(214, WrongPin));
        }

        var result = await _handler.HandleAsync(new ReopenLockerCommand(214, CorrectPin));

        Assert.Equal(AccessStatus.Blocked, result.Status);
    }

    [Fact]
    public async Task A_locker_with_no_rental_throws()
    {
        await Assert.ThrowsAsync<NoActiveRentalException>(
            () => _handler.HandleAsync(new ReopenLockerCommand(214, CorrectPin)));
    }
    
    [Fact]
    public async Task The_correct_pin_shows_nothing_owed_within_the_first_day()
    {
        AddRentalStarted(ago: TimeSpan.FromHours(20));

        var result = await _handler.HandleAsync(new ReopenLockerCommand(214, CorrectPin));

        Assert.Equal(AccessStatus.Granted, result.Status);
        Assert.Equal(0m, result.AmountOwed);
    }

    // Adds an active rental for locker 214 that started some time before "Now".
    private void AddRentalStarted(TimeSpan ago) =>
        _rentals.Add(new Rental(214, LockerSize.Medium, Now - ago, 16m,
            _hasher.Hash(new Pin(CorrectPin))));
}