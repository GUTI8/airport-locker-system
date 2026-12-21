using LockerSystem.Domain.Lockers;
using Microsoft.EntityFrameworkCore;

namespace LockerSystem.Infrastructure.Persistence.Queries;

/// <summary>One locker tile on the admin wall: only what the screen needs.</summary>
public sealed record LockerTile(int Number, LockerSize Size, LockerStatus Status);

/// <summary>How many lockers of a size exist, and how many are free.</summary>
public sealed record SizeAvailability(LockerSize Size, int Total, int Available);

/// <summary>Read-only queries for the admin locker wall and the kiosk's size screen.</summary>
public sealed class LockerWallQueries
{
    private readonly LockerSystemDbContext _context;

    public LockerWallQueries(LockerSystemDbContext context) => _context = context;

    /// <summary>Every locker, in wall order. A projection: 3 columns, no tracking.</summary>
    public async Task<IReadOnlyList<LockerTile>> GetWallAsync() =>
        await _context.Lockers
            .OrderBy(l => l.Number)
            .Select(l => new LockerTile(l.Number, l.Size, l.Status))
            .ToListAsync();

    /// <summary>Totals per size, counted by the database in ONE query.</summary>
    public async Task<IReadOnlyList<SizeAvailability>> GetAvailabilityAsync()
    {
        var rows = await _context.Lockers
            .GroupBy(l => l.Size)
            .Select(g => new SizeAvailability(
                g.Key,
                g.Count(),
                g.Count(l => l.Status == LockerStatus.Available)))
            .ToListAsync();

        // Sort in memory: the enum's order (Small, Medium, Large, Oversize), not alphabetical.
        return rows.OrderBy(r => r.Size).ToList();
    }
}