using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Domain.Tests.Pricing;

public class ChargeCalculatorTests
{
    private static readonly ChargeCalculator Calculator =
        new(PriceList.Default, gracePeriod: TimeSpan.FromHours(1));

    [Theory]
    [InlineData(0, 0, 1)]      // just rented
    [InlineData(20, 0, 1)]
    [InlineData(24, 0, 1)]     // exactly one day
    [InlineData(25, 0, 1)]     // one day + the full 1 h grace
    [InlineData(25, 1, 2)]     // one minute past the grace: a second day starts
    [InlineData(48, 0, 2)]
    [InlineData(49, 1, 3)]
    [InlineData(96, 0, 4)]     // four days
    public void Days_to_charge_counts_every_started_day_after_the_grace_period(
        int hours, int minutes, int expectedDays)
    {
        var storedFor = new TimeSpan(hours, minutes, 0);

        var days = Calculator.DaysToCharge(storedFor);

        Assert.Equal(expectedDays, days);
    }

    [Fact]
    public void Upfront_charge_is_one_day_of_the_locker_size()
    {
        Assert.Equal(16m, Calculator.UpfrontCharge(LockerSize.Medium));
    }

    [Fact]
    public void Four_days_in_a_medium_locker_owes_48_at_pickup()
    {
        // The customer paid $16 up front, stored for 4 days ($64 in total).
        var owed = Calculator.AmountOwed(
            LockerSize.Medium, storedFor: TimeSpan.FromDays(4), alreadyPaid: 16m);

        Assert.Equal(48m, owed);
    }

    [Fact]
    public void Collecting_within_the_first_day_owes_nothing()
    {
        var owed = Calculator.AmountOwed(
            LockerSize.Large, storedFor: TimeSpan.FromHours(10), alreadyPaid: 20m);

        Assert.Equal(0m, owed);
    }

    [Fact]
    public void Amount_owed_is_never_negative()
    {
        // Paid more than needed (for example staff took an extra payment by mistake).
        var owed = Calculator.AmountOwed(
            LockerSize.Small, storedFor: TimeSpan.FromHours(5), alreadyPaid: 50m);

        Assert.Equal(0m, owed);
    }

    [Fact]
    public void With_no_grace_period_one_minute_over_a_day_starts_a_second_day()
    {
        var noGrace = new ChargeCalculator(PriceList.Default, TimeSpan.Zero);

        Assert.Equal(2, noGrace.DaysToCharge(new TimeSpan(24, 1, 0)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(24)]
    public void Grace_period_must_be_between_0_and_24_hours(int graceHours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ChargeCalculator(PriceList.Default, TimeSpan.FromHours(graceHours)));
    }

    [Fact]
    public void Negative_storage_time_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Calculator.DaysToCharge(TimeSpan.FromHours(-2)));
    }
    
    [Fact]
    public void A_surfboard_stored_for_3_days_and_2_hours_owes_75_at_pickup()
    {
        // 74 h - 1 h grace = 73 h = 3.04 days, rounded up to 4 days x $25 = $100. Minus $25 paid = $75.
        var storedFor = new TimeSpan(days: 3, hours: 2, minutes: 0, seconds: 0);

        var owed = Calculator.AmountOwed(LockerSize.Oversize, storedFor, alreadyPaid: 25m);

        Assert.Equal(75m, owed);
    }
}