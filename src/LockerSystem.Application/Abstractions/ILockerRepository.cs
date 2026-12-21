using LockerSystem.Domain.Lockers;

namespace LockerSystem.Application.Abstractions;

public interface ILockerRepository
{
    /// <summary>The lowest-numbered free locker of this size, or null if none is free.</summary>
    Task<Locker?> FindAvailableAsync(LockerSize size, CancellationToken cancellationToken = default);

    Task<Locker?> GetAsync(int number, CancellationToken cancellationToken = default);
}