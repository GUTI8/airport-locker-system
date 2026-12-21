using LockerSystem.Application.Abstractions;

namespace LockerSystem.Infrastructure.Persistence.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly LockerSystemDbContext _context;

    public EfUnitOfWork(LockerSystemDbContext context) => _context = context;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}