using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Application.Rentals;

/// <summary>What the kiosk sends: the locker number and the PIN typed at screen R2.</summary>
public sealed record ReopenLockerCommand(int LockerNumber, string Pin);

/// <summary>The three normal outcomes of checking a PIN.</summary>
public enum AccessStatus
{
    Granted,
    WrongPin,
    Blocked
}

/// <summary>What happened, plus what the kiosk needs to show next.</summary>
public sealed record ReopenLockerResult(
    AccessStatus Status, int LockerNumber, decimal AmountOwed, int AttemptsLeft);

/// <summary>Use case: a customer comes back and enters their locker number and PIN.</summary>
public sealed class ReopenLockerHandler
{
    private readonly RentalAccessChecker _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ChargeCalculator _calculator;
    private readonly TimeProvider _time;

    public ReopenLockerHandler(
        RentalAccessChecker access, IUnitOfWork unitOfWork, ChargeCalculator calculator, TimeProvider time)
    {
        _access = access;
        _unitOfWork = unitOfWork;
        _calculator = calculator;
        _time = time;
    }

    public async Task<ReopenLockerResult> HandleAsync(
        ReopenLockerCommand command, CancellationToken cancellationToken = default)
    {
        var access = await _access.CheckAsync(command.LockerNumber, command.Pin, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);   // the attempt count changed

        var owed = access.IsGranted ? access.Rental.AmountOwed(_time.GetUtcNow(), _calculator) : 0m;

        return new ReopenLockerResult(
            access.Status, access.Locker.Number, owed, access.Rental.PinAttemptsLeft);
    }
}