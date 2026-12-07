using LockerSystem.Domain.Lockers;

namespace LockerSystem.Domain.Pricing;

/// <summary>
/// Works out how much a rental costs:
/// the first 24 hours are paid up front, and every extra started day is paid at pickup.
/// A grace period is allowed once, at pickup.
/// </summary>
public sealed class ChargeCalculator
{
    private static readonly TimeSpan OneDay = TimeSpan.FromHours(24);

    private readonly PriceList _priceList;
    private readonly TimeSpan _gracePeriod;

    public ChargeCalculator(PriceList priceList, TimeSpan gracePeriod)
    {
        if (gracePeriod < TimeSpan.Zero || gracePeriod >= OneDay)
        {
            throw new ArgumentOutOfRangeException(
                nameof(gracePeriod), "Grace period must be between 0 and 24 hours.");
        }

        _priceList = priceList;
        _gracePeriod = gracePeriod;
    }

    /// <summary>What the customer pays when renting: one day.</summary>
    public decimal UpfrontCharge(LockerSize size) => _priceList.GetDailyRate(size);

    /// <summary>How many days to charge for, in total, for this length of storage.</summary>
    public int DaysToCharge(TimeSpan storedFor)
    {
        if (storedFor < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(storedFor), "Storage time cannot be negative.");
        }

        var billableTime = storedFor - _gracePeriod;
        if (billableTime <= TimeSpan.Zero)
        {
            return 1;
        }

        var days = (int)Math.Ceiling(billableTime / OneDay);
        return Math.Max(1, days);
    }

    /// <summary>The total price for the whole stay.</summary>
    public decimal TotalCharge(LockerSize size, TimeSpan storedFor) =>
        DaysToCharge(storedFor) * _priceList.GetDailyRate(size);

    /// <summary>What the customer still has to pay. Never below zero.</summary>
    public decimal AmountOwed(LockerSize size, TimeSpan storedFor, decimal alreadyPaid) =>
        Math.Max(0m, TotalCharge(size, storedFor) - alreadyPaid);
}