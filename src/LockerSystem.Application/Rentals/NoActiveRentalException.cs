namespace LockerSystem.Application.Rentals;

/// <summary>The locker number has no rental in progress (a typo, or nobody rented it).</summary>
public sealed class NoActiveRentalException : Exception
{
    public NoActiveRentalException(int lockerNumber)
        : base($"Locker {lockerNumber} has no active rental.")
    {
        LockerNumber = lockerNumber;
    }

    public int LockerNumber { get; }
}