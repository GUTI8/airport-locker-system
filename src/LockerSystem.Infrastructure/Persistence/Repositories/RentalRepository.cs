using LockerSystem.Application.Abstractions;
using LockerSystem.Domain.Rentals;
using Microsoft.EntityFrameworkCore;

namespace LockerSystem.Infrastructure.Persistence.Repositories;

public sealed class RentalRepository : IRentalRepository
{
    private readonly LockerSystemDbContext _context;

    public RentalRepository(LockerSystemDbContext context) => _context = context;

    public void Add(Rental rental) => _context.Rentals.Add(rental);

    public Task<Rental?> GetActiveForLockerAsync(int lockerNumber, CancellationToken cancellationToken = default) =>
        _context.Rentals
            .Where(r => r.LockerNumber == lockerNumber && r.EndedAt == null)   // not IsActive: it isn't a column
            .SingleOrDefaultAsync(cancellationToken);
}

