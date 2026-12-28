namespace LockerSystem.Application.Rentals;

/// <summary>The customer pressed "I'm finished" but still owes money.</summary>
public sealed class BalanceOwingException : Exception
{
    public BalanceOwingException(int lockerNumber, decimal amountOwed)
        : base($"Locker {lockerNumber} still owes {amountOwed:C}. Please pay before finishing.")
    {
        LockerNumber = lockerNumber;
        AmountOwed = amountOwed;
    }

    public int LockerNumber { get; }
    public decimal AmountOwed { get; }
}