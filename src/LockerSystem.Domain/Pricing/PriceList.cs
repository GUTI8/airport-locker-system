using LockerSystem.Domain.Lockers;

namespace LockerSystem.Domain.Pricing;

/// <summary>
/// The price per 24 hours for each locker size.
/// It can't be created unless every size has a price above zero.
/// </summary>
public sealed class PriceList
{
    private readonly Dictionary<LockerSize, decimal> _dailyRates;

    public PriceList(IReadOnlyDictionary<LockerSize, decimal> dailyRates)
    {
        foreach (var size in Enum.GetValues<LockerSize>())
        {
            if (!dailyRates.TryGetValue(size, out var rate))
            {
                throw new ArgumentException(
                    $"Missing daily rate for {size}.", nameof(dailyRates));
            }

            if (rate <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dailyRates), $"Daily rate for {size} must be more than zero.");
            }
        }

        // Keep our own copy so nobody outside can change our prices later.
        _dailyRates = new Dictionary<LockerSize, decimal>(dailyRates);
    }

    public decimal GetDailyRate(LockerSize size) => _dailyRates[size];

    /// <summary>The prices we agreed on (AUD per 24 hours).</summary>
    public static PriceList Default { get; } = new(new Dictionary<LockerSize, decimal>
    {
        [LockerSize.Small] = 12m,
        [LockerSize.Medium] = 16m,
        [LockerSize.Large] = 20m,
        [LockerSize.Oversize] = 25m
    });
}
