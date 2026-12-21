using LockerSystem.Domain.Lockers;

namespace LockerSystem.Application.Rentals;

/// <summary>Every locker of the requested size is taken or disabled.</summary>
public sealed class NoLockerAvailableException : Exception
{
    public NoLockerAvailableException(LockerSize size)
        : base($"No {size} locker is available right now.")
    {
        Size = size;
    }

    public LockerSize Size { get; }
}