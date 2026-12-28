using LockerSystem.Application.Rentals;
using LockerSystem.Application.Tests.Fakes;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Tests.Rentals;

public class PayAndFinishHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
    private const string CorrectPin = "482913";
    private const string WrongPin = "111111";

    private readonly InMemoryLockerRepository _lockers = new();
    private readonly InMemoryRentalRepository _rentals = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePinHasher _hasher = new();
    private readonly Locker _locker214;
    private readonly PayBalanceHandler _pay;
    private readonly FinishRentalHandler _finish;

    public PayAndFinishHandlerTests()
    {
        _locker214 = new Locker(214, LockerSize.Medium);
        _locker214.Occupy();
        _lockers.Lockers.Add(_locker214);

        var access = new RentalAccessChecker(_lockers, _rentals, _hasher);
        var calculator = new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(1));
        var time = new FixedTimeProvider(Now);

        _pay = new PayBalanceHandler(access, _unitOfWork, calculator, time);
        _finish = new FinishRentalHandler(access, _unitOfWork, calculator, time);
    }

    [Fact]
    public async Task Paying_after_4_days_charges_exactly_48()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromDays(4));

        var result = await _pay.HandleAsync(new PayBalanceCommand(214, CorrectPin));

        Assert.Equal(48m, result.AmountPaid);
        Assert.Equal(64m, rental.AmountPaid);   // $16 up front + $48 now
    }

    [Fact]
    public async Task Paying_within_the_first_day_charges_nothing()
    {
        AddRentalStarted(ago: TimeSpan.FromHours(5));

        var result = await _pay.HandleAsync(new PayBalanceCommand(214, CorrectPin));

        Assert.Equal(0m, result.AmountPaid);
    }

    [Fact]
    public async Task A_wrong_pin_pays_nothing()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromDays(4));

        var result = await _pay.HandleAsync(new PayBalanceCommand(214, WrongPin));

        Assert.Equal(AccessStatus.WrongPin, result.Status);
        Assert.Equal(16m, rental.AmountPaid);   // unchanged
    }

    [Fact]
    public async Task Finishing_when_nothing_is_owed_ends_the_rental_and_frees_the_locker()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromHours(5));

        var result = await _finish.HandleAsync(new FinishRentalCommand(214, CorrectPin));

        Assert.Equal(AccessStatus.Granted, result.Status);
        Assert.False(rental.IsActive);
        Assert.True(_locker214.IsAvailable);
    }

    [Fact]
    public async Task Finishing_while_money_is_owed_is_refused_and_the_locker_stays_occupied()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromDays(4));

        await Assert.ThrowsAsync<BalanceOwingException>(
            () => _finish.HandleAsync(new FinishRentalCommand(214, CorrectPin)));

        Assert.True(rental.IsActive);
        Assert.Equal(LockerStatus.Occupied, _locker214.Status);
    }

    [Fact]
    public async Task Paying_then_finishing_completes_the_whole_journey()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromDays(4));

        await _pay.HandleAsync(new PayBalanceCommand(214, CorrectPin));
        await _finish.HandleAsync(new FinishRentalCommand(214, CorrectPin));

        Assert.False(rental.IsActive);
        Assert.True(_locker214.IsAvailable);
    }

    [Fact]
    public async Task Finishing_with_a_wrong_pin_leaves_everything_as_it_was()
    {
        var rental = AddRentalStarted(ago: TimeSpan.FromHours(5));
        
        var result = await _finish.HandleAsync(new FinishRentalCommand(214, WrongPin));

        Assert.Equal(AccessStatus.WrongPin, result.Status);
        Assert.True(rental.IsActive);
        Assert.Equal(LockerStatus.Occupied, _locker214.Status);
    }

    private Rental AddRentalStarted(TimeSpan ago)
    {
        var rental = new Rental(214, LockerSize.Medium, Now - ago, 16m, _hasher.Hash(new Pin(CorrectPin)));
        _rentals.Add(rental);
        return rental;
    }
}