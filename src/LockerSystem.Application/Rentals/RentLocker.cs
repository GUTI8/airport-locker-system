using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Rentals;

/// <summary>What the kiosk sends: the chosen size and the PIN typed twice (already matched).</summary>
public sealed record RentLockerCommand(LockerSize Size, string Pin);

/// <summary>What the kiosk shows on the "Payment successful" screen.</summary>
public sealed record RentLockerResult(
    int LockerNumber, LockerSize Size, decimal AmountCharged, DateTimeOffset PaidUntil);

/// <summary>Use case: a customer rents a locker.</summary>
public sealed class RentLockerHandler
{
    private readonly ILockerRepository _lockers;
    private readonly IRentalRepository _rentals;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPinHasher _pinHasher;
    private readonly ChargeCalculator _calculator;
    private readonly TimeProvider _time;

    public RentLockerHandler(
        ILockerRepository lockers,
        IRentalRepository rentals,
        IUnitOfWork unitOfWork,
        IPinHasher pinHasher,
        ChargeCalculator calculator,
        TimeProvider time)
    {
        _lockers = lockers;
        _rentals = rentals;
        _unitOfWork = unitOfWork;
        _pinHasher = pinHasher;
        _calculator = calculator;
        _time = time;
    }

    public async Task<RentLockerResult> HandleAsync(
        RentLockerCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Validate first, before changing anything.
        var pin = new Pin(command.Pin);

        // 2. Find a free locker of the chosen size.
        var locker = await _lockers.FindAvailableAsync(command.Size, cancellationToken)
            ?? throw new NoLockerAvailableException(command.Size);

        // 3. Work out the charge and the time.
        var now = _time.GetUtcNow();
        var upfront = _calculator.UpfrontCharge(locker.Size);

        // 4. Change the domain objects (their own methods enforce the rules).
        locker.Occupy();
        var rental = new Rental(locker.Number, locker.Size, now, upfront, _pinHasher.Hash(pin));
        _rentals.Add(rental);

        // 5. Save everything together.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RentLockerResult(locker.Number, locker.Size, upfront, now.AddHours(24));
    }
}