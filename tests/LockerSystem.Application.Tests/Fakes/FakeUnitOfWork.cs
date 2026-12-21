using LockerSystem.Application.Abstractions;

namespace LockerSystem.Application.Tests.Fakes;

/// <summary>Counts saves, so tests can check that changes were (or weren't) saved.</summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}