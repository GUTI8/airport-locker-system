using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Lockers;
using Microsoft.EntityFrameworkCore;

namespace LockerSystem.Infrastructure.Persistence.Repositories;

public sealed class LockerRepository : ILockerRepository
{
    private readonly LockerSystemDbContext _context;

    public LockerRepository(LockerSystemDbContext context) => _context = context;

    public Task<Locker?> FindAvailableAsync(LockerSize size, CancellationToken cancellationToken = default) =>
        _context.Lockers
            .Where(l => l.Size == size && l.Status == LockerStatus.Available)
            .OrderBy(l => l.Number)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Locker?> GetAsync(int number, CancellationToken cancellationToken = default) =>
        _context.Lockers.FirstOrDefaultAsync(l => l.Number == number, cancellationToken);
}