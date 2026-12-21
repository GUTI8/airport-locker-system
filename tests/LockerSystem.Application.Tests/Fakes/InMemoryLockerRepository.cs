using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Lockers;

namespace LockerSystem.Application.Tests.Fakes;

public sealed class InMemoryLockerRepository : ILockerRepository
{
    public List<Locker> Lockers { get; } = [];

    public Task<Locker?> FindAvailableAsync(LockerSize size, CancellationToken cancellationToken = default) =>
        Task.FromResult(Lockers
            .Where(l => l.Size == size && l.IsAvailable)
            .OrderBy(l => l.Number)
            .FirstOrDefault());

    public Task<Locker?> GetAsync(int number, CancellationToken cancellationToken = default) =>
        Task.FromResult(Lockers.FirstOrDefault(l => l.Number == number));
}