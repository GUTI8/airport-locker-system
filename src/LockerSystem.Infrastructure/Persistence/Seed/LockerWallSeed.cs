using LockerSystem.Domain.Lockers;

namespace LockerSystem.Infrastructure.Persistence.Seed;

/// <summary>
/// The 36 physical lockers on the wall, loaded into the database by the first migration.
/// </summary>
public static class LockerWallSeed
{
    public const int OversizeCount = 8;
    public const int SmlColumns = 7;

    public static object[] Lockers()
    {
        var lockers = new List<object>();

        // Oversize zone: 101-108
        for (var number = 101; number < 101 + OversizeCount; number++)
        {
            lockers.Add(Locker(number, LockerSize.Oversize));
        }

        // S/M/L zone: 201-228, each column is Large, Medium, Small, Small (top to bottom)
        var next = 201;
        for (var column = 0; column < SmlColumns; column++)
        {
            lockers.Add(Locker(next++, LockerSize.Large));
            lockers.Add(Locker(next++, LockerSize.Medium));
            lockers.Add(Locker(next++, LockerSize.Small));
            lockers.Add(Locker(next++, LockerSize.Small));
        }

        return lockers.ToArray();
    }

    // EF Core seed data uses plain values with the same names as the properties.
    private static object Locker(int number, LockerSize size) =>
        new { Number = number, Size = size, Status = LockerStatus.Available };
}