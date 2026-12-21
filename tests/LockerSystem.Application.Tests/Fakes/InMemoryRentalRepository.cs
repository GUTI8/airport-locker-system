using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Rentals;

namespace LockerSystem.Application.Tests.Fakes;

public sealed class InMemoryRentalRepository : IRentalRepository
{
    public List<Rental> Rentals { get; } = [];

    public void Add(Rental rental) => Rentals.Add(rental);

    public Task<Rental?> GetActiveForLockerAsync(int lockerNumber, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rentals.FirstOrDefault(r => r.LockerNumber == lockerNumber && r.IsActive));
}