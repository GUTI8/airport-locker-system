using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Rentals;

/// <summary>What the PIN check found, plus the rental and locker it found them on.</summary>
public sealed record RentalAccessResult(AccessStatus Status, Rental Rental, Locker Locker)
{
    public bool IsGranted => Status == AccessStatus.Granted;
}

/// <summary>
/// The first steps of every re-open action (reopen, pay, finish):
/// find the rental, check the PIN, and block the locker on the 3rd wrong try.
/// It does NOT save: each use case saves once, at its end (unit of work).
/// </summary>
public sealed class RentalAccessChecker
{
    private readonly ILockerRepository _lockers;
    private readonly IRentalRepository _rentals;
    private readonly IPinHasher _pinHasher;

    public RentalAccessChecker(ILockerRepository lockers, IRentalRepository rentals, IPinHasher pinHasher)
    {
        _lockers = lockers;
        _rentals = rentals;
        _pinHasher = pinHasher;
    }

    public async Task<RentalAccessResult> CheckAsync(
        int lockerNumber, string pinText, CancellationToken cancellationToken = default)
    {
        var pin = new Pin(pinText);

        var rental = await _rentals.GetActiveForLockerAsync(lockerNumber, cancellationToken)
            ?? throw new NoActiveRentalException(lockerNumber);

        var locker = await _lockers.GetAsync(lockerNumber, cancellationToken)
            ?? throw new NoActiveRentalException(lockerNumber);

        var check = rental.CheckPin(pin, _pinHasher);

        if (check == PinCheckResult.Blocked && locker.Status == LockerStatus.Occupied)
        {
            locker.Block();
        }

        var status = check switch
        {
            PinCheckResult.Correct => AccessStatus.Granted,
            PinCheckResult.Wrong => AccessStatus.WrongPin,
            _ => AccessStatus.Blocked
        };

        return new RentalAccessResult(status, rental, locker);
    }
}