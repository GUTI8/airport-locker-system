using LockerSystem.Domain.Rentals;

namespace LockerSystem.Application.Abstractions;

public interface IRentalRepository
{
    void Add(Rental rental);

    /// <summary>The rental currently using this locker, or null if it has none.</summary>
    Task<Rental?> GetActiveForLockerAsync(int lockerNumber, CancellationToken cancellationToken = default);
}