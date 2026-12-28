using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Application.Rentals;

public sealed record FinishRentalCommand(int LockerNumber, string Pin);

public sealed record FinishRentalResult(AccessStatus Status, int LockerNumber, int AttemptsLeft);

/// <summary>Use case: screen R4, the customer presses "I'm finished".</summary>
public sealed class FinishRentalHandler
{
    private readonly RentalAccessChecker _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ChargeCalculator _calculator;
    private readonly TimeProvider _time;

    public FinishRentalHandler(
        RentalAccessChecker access, IUnitOfWork unitOfWork, ChargeCalculator calculator, TimeProvider time)
    {
        _access = access;
        _unitOfWork = unitOfWork;
        _calculator = calculator;
        _time = time;
    }

    public async Task<FinishRentalResult> HandleAsync(
        FinishRentalCommand command, CancellationToken cancellationToken = default)
    {
        var access = await _access.CheckAsync(command.LockerNumber, command.Pin, cancellationToken);

        if (access.IsGranted)
        {
            var now = _time.GetUtcNow();
            var owed = access.Rental.AmountOwed(now, _calculator);
            if (owed > 0)
            {
                throw new BalanceOwingException(access.Locker.Number, owed);
            }

            access.Rental.Finish(now, _calculator);   // the rental ends...
            access.Locker.Release();                  // ...and the locker is free for the next customer
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);   // both changes saved together

        return new FinishRentalResult(access.Status, access.Locker.Number, access.Rental.PinAttemptsLeft);
    }
}