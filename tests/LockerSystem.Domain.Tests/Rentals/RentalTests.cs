using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Pricing;
using LockerSystem.Domain.Rentals;
using LockerSystem.Domain.Security;
using LockerSystem.Domain.Tests.Fakes;

namespace LockerSystem.Domain.Tests.Rentals;

public class RentalTests
{
    private static readonly ChargeCalculator Calculator =
        new(PriceList.Default, gracePeriod: TimeSpan.FromHours(1));

    // 9:00 am on 7 Dec 2026, Adelaide time (+10:30)
    private static readonly DateTimeOffset Start =
        new(2026, 12, 7, 9, 0, 0, TimeSpan.FromHours(10.5));
    
    private static readonly FakePinHasher Hasher = new();
    private static readonly Pin CorrectPin = new("482913");
    private static readonly Pin WrongPin = new("111111");

    [Fact]
    public void A_new_rental_is_active_and_has_the_upfront_payment()
    {
        var rental = CreateMediumRental();

        Assert.True(rental.IsActive);
        Assert.Equal(16m, rental.AmountPaid);
        Assert.Null(rental.EndedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-16)]
    public void The_upfront_payment_must_be_more_than_zero(int payment)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rental(214, LockerSize.Medium, Start, payment, "380034"));
    }

    [Fact]
    public void Nothing_is_owed_during_the_first_day()
    {
        var rental = CreateMediumRental();

        Assert.Equal(0m, rental.AmountOwed(Start.AddHours(20), Calculator));
    }

    [Fact]
    public void After_4_days_48_dollars_are_owed()
    {
        var rental = CreateMediumRental();

        Assert.Equal(48m, rental.AmountOwed(Start.AddDays(4), Calculator));
    }

    [Fact]
    public void Paying_the_balance_clears_what_is_owed()
    {
        var rental = CreateMediumRental();
        var pickup = Start.AddDays(4);

        rental.RecordPayment(48m);

        Assert.Equal(0m, rental.AmountOwed(pickup, Calculator));
        Assert.Equal(64m, rental.AmountPaid);
    }

    [Fact]
    public void A_rental_cannot_finish_while_money_is_owed()
    {
        var rental = CreateMediumRental();

        Assert.Throws<InvalidOperationException>(
            () => rental.Finish(Start.AddDays(4), Calculator));
        Assert.True(rental.IsActive);
    }

    [Fact]
    public void Finishing_after_paying_ends_the_rental()
    {
        var rental = CreateMediumRental();
        var pickup = Start.AddDays(4);
        rental.RecordPayment(48m);

        rental.Finish(pickup, Calculator);

        Assert.False(rental.IsActive);
        Assert.Equal(pickup, rental.EndedAt);
    }

    [Fact]
    public void A_finished_rental_cannot_take_more_payments()
    {
        var rental = CreateMediumRental();
        rental.Finish(Start.AddHours(5), Calculator);

        Assert.Throws<InvalidOperationException>(() => rental.RecordPayment(10m));
    }

    [Fact]
    public void Time_before_the_rental_started_throws()
    {
        var rental = CreateMediumRental();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rental.StoredFor(Start.AddMinutes(-1)));
    }
    
    [Fact]
    public void A_customer_who_keeps_the_locker_owes_32_dollars_two_days_later()
    {
        // Day 6: 144 h - 1 h grace = 5.96 days -> 6 days x $16 = $96. Paid $16 + $48 = $64. Owes $32.
        var rental = CreateMediumRental();

        rental.RecordPayment(48m);   // day 4: pays what's owed and keeps the locker

        Assert.Equal(0m, rental.AmountOwed(Start.AddDays(4), Calculator));    // all paid at day 4
        Assert.True(rental.IsActive);                                          // still renting
        Assert.Equal(32m, rental.AmountOwed(Start.AddDays(6), Calculator));   // day 6: owes 2 more days
    }
    
    [Fact]
    public void A_rental_needs_a_pin_hash()
    {
        Assert.Throws<ArgumentException>(
            () => new Rental(214, LockerSize.Medium, Start, 16m, pinHash: ""));
    }

    [Fact]
    public void The_correct_pin_is_accepted()
    {
        var rental = CreateMediumRental();

        Assert.Equal(PinCheckResult.Correct, rental.CheckPin(CorrectPin, Hasher));
    }

    [Fact]
    public void A_wrong_pin_uses_up_one_attempt()
    {
        var rental = CreateMediumRental();

        var result = rental.CheckPin(WrongPin, Hasher);

        Assert.Equal(PinCheckResult.Wrong, result);
        Assert.Equal(2, rental.PinAttemptsLeft);
    }

    [Fact]
    public void Three_wrong_pins_block_the_rental()
    {
        var rental = CreateMediumRental();

        rental.CheckPin(WrongPin, Hasher);
        rental.CheckPin(WrongPin, Hasher);
        var third = rental.CheckPin(WrongPin, Hasher);

        Assert.Equal(PinCheckResult.Blocked, third);
        Assert.True(rental.IsPinBlocked);
    }

    [Fact]
    public void A_blocked_rental_refuses_even_the_correct_pin()
    {
        var rental = CreateBlockedRental();

        Assert.Equal(PinCheckResult.Blocked, rental.CheckPin(CorrectPin, Hasher));
    }

    [Fact]
    public void A_correct_pin_clears_earlier_wrong_attempts()
    {
        var rental = CreateMediumRental();
        rental.CheckPin(WrongPin, Hasher);
        rental.CheckPin(WrongPin, Hasher);

        rental.CheckPin(CorrectPin, Hasher);

        Assert.Equal(3, rental.PinAttemptsLeft);
    }

    [Fact]
    public void Staff_reset_removes_the_block()
    {
        var rental = CreateBlockedRental();

        rental.ResetPinBlock();

        Assert.False(rental.IsPinBlocked);
    }
    // After_a_staff_reset_the_correct_pin_works_again: 3 wrong PINs, staff reset the block,
    // then the customer types the correct PIN. What should CheckPin return?
    //
    // How to approach it:
    // Start from the CreateBlockedRental() helper, which already gives you a rental after 3 wrong PINs.
    //     Call the staff reset method.
    //     Check the PIN with CorrectPin.
    //     Fail on purpose first: expect PinCheckResult.Blocked, run it, and see it go red.
    // Then change it to the answer you think is right and see it go green.
    [Fact]
    public void After_a_staff_reset_the_correct_pin_works_again()
    {
        var rental = CreateBlockedRental();
        rental.ResetPinBlock();
        
        var result = rental.CheckPin(CorrectPin, Hasher);
        
        Assert.Equal(PinCheckResult.Correct, result);
        Assert.Equal(Rental.MaxPinAttempts, rental.PinAttemptsLeft);
    }

    private static Rental CreateBlockedRental()
    {
        var rental = CreateMediumRental();
        for (var i = 0; i < Rental.MaxPinAttempts; i++)
        {
            rental.CheckPin(WrongPin, Hasher);
        }
        return rental;
    }
    
    // private static Rental CreateMediumRental() =>
    //     new(lockerNumber: 214, LockerSize.Medium, Start, upfrontPayment: 16m);
    
    private static Rental CreateMediumRental() =>
        new(lockerNumber: 214, LockerSize.Medium, Start, upfrontPayment: 16m,
            pinHash: Hasher.Hash(CorrectPin));
}