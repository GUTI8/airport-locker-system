using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;

namespace LockerSystem.Domain.Tests.Pricing;

public class PriceListTests
{
    [Theory]
    [InlineData(LockerSize.Small, 12)]
    [InlineData(LockerSize.Medium, 16)]
    [InlineData(LockerSize.Large, 20)]
    [InlineData(LockerSize.Oversize, 25)]
    public void Default_price_list_has_the_agreed_daily_rates(LockerSize size, int expectedDollars)
    {
        // Act
        var rate = PriceList.Default.GetDailyRate(size);

        // Assert
        Assert.Equal(expectedDollars, rate);
    }

    [Fact]
    public void Creating_a_price_list_with_a_missing_size_throws()
    {
        // Arrange: Oversize is missing
        var rates = new Dictionary<LockerSize, decimal>
        {
            [LockerSize.Small] = 12m,
            [LockerSize.Medium] = 16m,
            [LockerSize.Large] = 20m
        };

        // Act + Assert
        Assert.Throws<ArgumentException>(() => new PriceList(rates));
    }

    [Fact]
    public void Creating_a_price_list_with_a_zero_price_throws()
    {
        var rates = new Dictionary<LockerSize, decimal>
        {
            [LockerSize.Small] = 0m,
            [LockerSize.Medium] = 16m,
            [LockerSize.Large] = 20m,
            [LockerSize.Oversize] = 25m
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new PriceList(rates));
    }

    [Fact]
    public void Changing_the_original_dictionary_does_not_change_the_price_list()
    {
        var rates = new Dictionary<LockerSize, decimal>
        {
            [LockerSize.Small] = 12m,
            [LockerSize.Medium] = 16m,
            [LockerSize.Large] = 20m,
            [LockerSize.Oversize] = 25m
        };
        var priceList = new PriceList(rates);

        rates[LockerSize.Small] = 999m;   // someone tries to change it from outside

        Assert.Equal(12m, priceList.GetDailyRate(LockerSize.Small));
    }
}