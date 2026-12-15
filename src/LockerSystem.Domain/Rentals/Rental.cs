using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Security;

namespace LockerSystem.Domain.Rentals;

/// <summary>
/// One customer's stay in one locker: from renting until they finish.
/// </summary>
public sealed class Rental
{
    public Rental(int lockerNumber, LockerSize size, DateTimeOffset startedAt, decimal upfrontPayment, string pinHash)
    {
        if (lockerNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lockerNumber), "Locker number must be greater than zero.");
        }

        if (upfrontPayment <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(upfrontPayment), "The first day must be paid up front.");
        }
        
        if (string.IsNullOrWhiteSpace(pinHash))
        {
            throw new ArgumentException("A rental needs a PIN hash.", nameof(pinHash));
        }

        Id = Guid.NewGuid();
        LockerNumber = lockerNumber;
        Size = size;
        StartedAt = startedAt.ToUniversalTime();
        AmountPaid = upfrontPayment;
        PinHash = pinHash;
    }
    
    // Used only by EF Core when loading a rental from the database.
    // EF fills in the real values straight after.
    private Rental()
    {
        PinHash = null!;
    }

    public Guid Id { get; }
    public int LockerNumber { get; }
    public LockerSize Size { get; }
    public DateTimeOffset StartedAt { get; }
    public decimal AmountPaid { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    public bool IsActive => EndedAt is null;
    
    public const int MaxPinAttempts = 3;

    public string PinHash { get; }
    public int FailedPinAttempts { get; private set; }

    public bool IsPinBlocked => FailedPinAttempts >= MaxPinAttempts;
    public int PinAttemptsLeft => Math.Max(0, MaxPinAttempts - FailedPinAttempts);
     
    /// <summary>How long the bag has been stored, up to the given moment.</summary>
    public TimeSpan StoredFor(DateTimeOffset now)
    {
        if (now < StartedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(now), "Time cannot be before the rental started.");
        }

        return now - StartedAt;
    }

    /// <summary>What the customer still owes at the given moment.</summary>
    public decimal AmountOwed(DateTimeOffset now, ChargeCalculator calculator) =>
        calculator.AmountOwed(Size, StoredFor(now), AmountPaid);

    /// <summary>The customer paid some or all of what they owe.</summary>
    public void RecordPayment(decimal amount)
    {
        EnsureActive();

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), "Payment must be more than zero.");
        }

        AmountPaid += amount;
    }

    /// <summary>The customer chose "I'm finished". Only allowed when nothing is owed.</summary>
    public void Finish(DateTimeOffset now, ChargeCalculator calculator)
    {
        EnsureActive();

        var owed = AmountOwed(now, calculator);
        if (owed > 0)
        {
            throw new InvalidOperationException(
                $"Rental for locker {LockerNumber} still owes {owed:C}. Pay before finishing.");
        }

        EndedAt = now.ToUniversalTime();
    }
    
    /// <summary>
    /// Checks the PIN typed at the kiosk. 3 wrong tries block the rental until staff reset it.
    /// </summary>
    public PinCheckResult CheckPin(Pin pin, IPinHasher hasher)
    {
        EnsureActive();

        if (IsPinBlocked)
        {
            return PinCheckResult.Blocked;   // even the correct PIN is refused now
        }

        if (hasher.Verify(pin, PinHash))
        {
            FailedPinAttempts = 0;           // a correct PIN clears earlier mistakes
            return PinCheckResult.Correct;
        }

        FailedPinAttempts++;
        return IsPinBlocked ? PinCheckResult.Blocked : PinCheckResult.Wrong;
    }

    /// <summary>Staff pressed "Reset PIN block" in the admin area.</summary>
    public void ResetPinBlock()
    {
        EnsureActive();
        FailedPinAttempts = 0;
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException(
                $"Rental for locker {LockerNumber} has already finished.");
        }
    }
}