using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Application.Rentals;

/// <summary>Only the locker and PIN: the SERVER decides the amount, never the kiosk.</summary>
public sealed record PayBalanceCommand(int LockerNumber, string Pin);

public sealed record PayBalanceResult(
    AccessStatus Status, int LockerNumber, decimal AmountPaid, decimal TotalPaid, int AttemptsLeft);

/// <summary>Use case: screen R3, the customer pays everything owed so far.</summary>
public sealed class PayBalanceHandler
{
    private readonly RentalAccessChecker _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ChargeCalculator _calculator;
    private readonly TimeProvider _time;

    public PayBalanceHandler(
        RentalAccessChecker access, IUnitOfWork unitOfWork, ChargeCalculator calculator, TimeProvider time)
    {
        _access = access;
        _unitOfWork = unitOfWork;
        _calculator = calculator;
        _time = time;
    }

    public async Task<PayBalanceResult> HandleAsync(
        PayBalanceCommand command, CancellationToken cancellationToken = default)
    {
        var access = await _access.CheckAsync(command.LockerNumber, command.Pin, cancellationToken);
        var rental = access.Rental;

        var amountPaid = 0m;
        if (access.IsGranted)
        {
            amountPaid = rental.AmountOwed(_time.GetUtcNow(), _calculator);
            if (amountPaid > 0)
            {
                // Phase 4: the real card payment happens here, BEFORE we record it.
                rental.RecordPayment(amountPaid);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PayBalanceResult(
            access.Status, access.Locker.Number, amountPaid, rental.AmountPaid, rental.PinAttemptsLeft);
    }
}