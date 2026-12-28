using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Security;

namespace LockerSystem.Application.Rentals;

/// <summary>What the kiosk sends: the locker number and the PIN typed at screen R2.</summary>
public sealed record ReopenLockerCommand(int LockerNumber, string Pin);

/// <summary>The three normal outcomes of checking a PIN.</summary>
public enum ReopenStatus
{
    PinAccepted,
    WrongPin,
    Blocked
}

/// <summary>What happened, plus what the kiosk needs to show next.</summary>
public sealed record ReopenLockerResult(
    ReopenStatus Status, int LockerNumber, decimal AmountOwed, int AttemptsLeft);

/// <summary>Use case: a customer comes back and enters their locker number and PIN.</summary>
public sealed class ReopenLockerHandler
{
    private readonly ILockerRepository _lockers;
    private readonly IRentalRepository _rentals;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPinHasher _pinHasher;
    private readonly ChargeCalculator _calculator;
    private readonly TimeProvider _time;

    public ReopenLockerHandler(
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

    public async Task<ReopenLockerResult> HandleAsync(
        ReopenLockerCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Validate first.
        var pin = new Pin(command.Pin);

        // 2. Find the rental and its locker.
        var rental = await _rentals.GetActiveForLockerAsync(command.LockerNumber, cancellationToken)
            ?? throw new NoActiveRentalException(command.LockerNumber);

        var locker = await _lockers.GetAsync(command.LockerNumber, cancellationToken)
            ?? throw new NoActiveRentalException(command.LockerNumber);

        // 3. Check the PIN (the Rental counts the attempts).
        var check = rental.CheckPin(pin, _pinHasher);

        // 4. The 3rd wrong PIN also blocks the physical locker.
        if (check == PinCheckResult.Blocked && locker.Status == LockerStatus.Occupied)
        {
            locker.Block();
        }

        // 5. Save: the attempt count (and maybe the block) changed.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return check switch
        {
            PinCheckResult.Correct => new ReopenLockerResult(
                ReopenStatus.PinAccepted, locker.Number,
                rental.AmountOwed(_time.GetUtcNow(), _calculator), rental.PinAttemptsLeft),

            PinCheckResult.Wrong => new ReopenLockerResult(
                ReopenStatus.WrongPin, locker.Number, 0m, rental.PinAttemptsLeft),

            _ => new ReopenLockerResult(ReopenStatus.Blocked, locker.Number, 0m, 0)
        };
    }
}