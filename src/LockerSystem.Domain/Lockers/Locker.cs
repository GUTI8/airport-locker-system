namespace LockerSystem.Domain.Lockers;

/// <summary>
/// One physical locker on the wall.
/// Its status can only change through the methods below, which enforce the rules.
/// </summary>
public sealed class Locker
{
    public Locker(int number, LockerSize size)
    {
        if (number <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(number), "Locker number must be greater than zero.");
        }

        Number = number;
        Size = size;
        Status = LockerStatus.Available;
    }

    public int Number { get; }
    public LockerSize Size { get; }
    public LockerStatus Status { get; private set; }

    public bool IsAvailable => Status == LockerStatus.Available;

    /// <summary>A customer rents it, or staff allocate it.</summary>
    public void Occupy() => ChangeStatus(from: LockerStatus.Available, to: LockerStatus.Occupied);

    /// <summary>The customer finished their rental.</summary>
    public void Release() => ChangeStatus(from: LockerStatus.Occupied, to: LockerStatus.Available);

    /// <summary>Too many wrong PINs.</summary>
    public void Block() => ChangeStatus(from: LockerStatus.Occupied, to: LockerStatus.Blocked);

    /// <summary>Staff reset the PIN block. The bag is still inside, so it goes back to Occupied.</summary>
    public void Unblock() => ChangeStatus(from: LockerStatus.Blocked, to: LockerStatus.Occupied);

    /// <summary>Take an empty locker out of service.</summary>
    public void Disable() => ChangeStatus(from: LockerStatus.Available, to: LockerStatus.Disabled);

    /// <summary>Put a disabled locker back into service.</summary>
    public void Enable() => ChangeStatus(from: LockerStatus.Disabled, to: LockerStatus.Available);

    private void ChangeStatus(LockerStatus from, LockerStatus to)
    {
        if (Status != from)
        {
            throw new InvalidOperationException(
                $"Locker {Number} is {Status}. It must be {from} to become {to}.");
        }

        Status = to;
    }
}
