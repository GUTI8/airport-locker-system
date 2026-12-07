using LockerSystem.Domain.Security;

namespace LockerSystem.Domain.Tests.Security;

public class PinTests
{
    [Theory]
    [InlineData("123456")]
    [InlineData("000000")]
    public void A_six_digit_pin_is_valid(string value)
    {
        var pin = new Pin(value);

        Assert.Equal(value, pin.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]      // too short
    [InlineData("1234567")]    // too long
    [InlineData("12a456")]     // a letter
    [InlineData("12 456")]     // a space
    public void An_invalid_pin_is_rejected(string? value)
    {
        Assert.Throws<ArgumentException>(() => new Pin(value!));
    }

    [Fact]
    public void A_pin_never_shows_its_digits_when_printed()
    {
        Assert.Equal("******", new Pin("482913").ToString());
    }

    [Fact]
    public void Two_pins_with_the_same_digits_are_equal()
    {
        Assert.Equal(new Pin("482913"), new Pin("482913"));
    }
}