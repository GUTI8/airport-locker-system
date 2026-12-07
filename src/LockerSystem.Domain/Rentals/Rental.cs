using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Domain.Rentals;

/// <summary>
/// One customer's stay in one locker: from renting until they finish.
/// </summary>
public sealed class Rental
{
    public Rental(int lockerNumber, LockerSize size, DateTimeOffset startedAt, decimal upfrontPayment)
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

        Id = Guid.NewGuid();
        LockerNumber = lockerNumber;
        Size = size;
        StartedAt = startedAt;
        AmountPaid = upfrontPayment;
    }

    public Guid Id { get; }
    public int LockerNumber { get; }
    public LockerSize Size { get; }
    public DateTimeOffset StartedAt { get; }
    public decimal AmountPaid { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    public bool IsActive => EndedAt is null;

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

        EndedAt = now;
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