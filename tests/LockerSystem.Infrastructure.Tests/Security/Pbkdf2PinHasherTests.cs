using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;
using LockerSystem.Infrastructure.Security;

namespace LockerSystem.Infrastructure.Tests.Security;

public class Pbkdf2PinHasherTests
{
    // Few iterations keep the tests fast. Real use keeps the 600,000 default.
    private static readonly Pbkdf2PinHasher Hasher = new(iterations: 1_000);
    private static readonly Pin CorrectPin = new("482913");
    private static readonly Pin WrongPin = new("111111");

    [Fact]
    public void The_hash_never_contains_the_pin()
    {
        var hash = Hasher.Hash(CorrectPin);

        Assert.DoesNotContain("482913", hash);
    }

    [Fact]
    public void Hashing_the_same_pin_twice_gives_different_hashes()
    {
        // Different random salt every time.
        Assert.NotEqual(Hasher.Hash(CorrectPin), Hasher.Hash(CorrectPin));
    }

    [Fact]
    public void The_stored_hash_has_three_parts_starting_with_the_iterations()
    {
        var parts = Hasher.Hash(CorrectPin).Split('.');

        Assert.Equal(3, parts.Length);
        Assert.Equal("1000", parts[0]);
    }

    [Fact]
    public void The_correct_pin_verifies()
    {
        var hash = Hasher.Hash(CorrectPin);

        Assert.True(Hasher.Verify(CorrectPin, hash));
    }

    [Fact]
    public void A_wrong_pin_does_not_verify()
    {
        var hash = Hasher.Hash(CorrectPin);

        Assert.False(Hasher.Verify(WrongPin, hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("1000.only-two-parts")]
    [InlineData("abc.AAAAAAAAAAAAAAAAAAAAAA==.AAAA")]   // iterations is not a number
    [InlineData("1000.%%%.###")]                        // not valid Base64
    public void A_damaged_stored_hash_never_verifies(string storedHash)
    {
        Assert.False(Hasher.Verify(CorrectPin, storedHash));
    }

    [Fact]
    public void Too_few_iterations_are_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pbkdf2PinHasher(iterations: 10));
    }

    [Fact]
    public void The_default_settings_work()
    {
        var realHasher = new Pbkdf2PinHasher();   // 600,000 iterations

        var hash = realHasher.Hash(CorrectPin);

        Assert.True(realHasher.Verify(CorrectPin, hash));
    }

    [Fact]
    public void A_rental_works_with_the_real_hasher()
    {
        // The Domain's Rental only knows IPinHasher, and here it gets the real one.
        var rental = new Rental(214, LockerSize.Medium, DateTimeOffset.UtcNow, 16m,
            pinHash: Hasher.Hash(CorrectPin));

        Assert.Equal(PinCheckResult.Wrong, rental.CheckPin(WrongPin, Hasher));
        Assert.Equal(PinCheckResult.Correct, rental.CheckPin(CorrectPin, Hasher));
    }

    [Fact]
    public void An_old_hash_still_verifies_after_the_iterations_are_raised()
    {
        // Create two hashers, one with iterations: 1_000 and one with the default.
        var oldHasher = new Pbkdf2PinHasher(iterations: 1_0000);
        var newHasher = new Pbkdf2PinHasher();   // 600,000 iterations
        
        //A customer rented last year, so their PIN was HASSHED with the old settings
        var hashStoredLastYear = oldHasher.Hash(CorrectPin);
        
        //     Act: they come back this year, and we check with the NEW hasher
        var isValid = newHasher.Verify(CorrectPin, hashStoredLastYear);
        
        //     Assert
        Assert.True(isValid);
        //Assert.False(isValid);
    }
}