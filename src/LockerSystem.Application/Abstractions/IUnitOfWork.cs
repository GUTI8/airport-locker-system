namespace LockerSystem.Application.Abstractions;

/// <summary>Saves every change made during one use case, all together.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}