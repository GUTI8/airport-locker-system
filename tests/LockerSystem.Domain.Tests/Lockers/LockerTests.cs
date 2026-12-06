using LockerSystem.Domain.Lockers;

namespace LockerSystem.Domain.Tests.Lockers;

public class LockerTests
{
    [Fact]
    public void A_new_locker_is_available()
    {
        var locker = new Locker(214, LockerSize.Medium);

        Assert.Equal(LockerStatus.Available, locker.Status);
        Assert.True(locker.IsAvailable);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void A_locker_number_must_be_greater_than_zero(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Locker(number, LockerSize.Small));
    }

    [Fact]
    public void Occupying_an_available_locker_makes_it_occupied()
    {
        var locker = new Locker(214, LockerSize.Medium);

        locker.Occupy();

        Assert.Equal(LockerStatus.Occupied, locker.Status);
    }

    [Fact]
    public void An_occupied_locker_cannot_be_occupied_again()
    {
        var locker = CreateOccupiedLocker();

        Assert.Throws<InvalidOperationException>(() => locker.Occupy());
    }

    [Fact]
    public void Releasing_an_occupied_locker_makes_it_available()
    {
        var locker = CreateOccupiedLocker();

        locker.Release();

        Assert.True(locker.IsAvailable);
    }

    [Fact]
    public void A_blocked_locker_goes_back_to_occupied_when_unblocked()
    {
        var locker = CreateOccupiedLocker();

        locker.Block();
        Assert.Equal(LockerStatus.Blocked, locker.Status);

        locker.Unblock();
        Assert.Equal(LockerStatus.Occupied, locker.Status);
    }

    [Fact]
    public void An_occupied_locker_cannot_be_disabled()
    {
        var locker = CreateOccupiedLocker();

        Assert.Throws<InvalidOperationException>(() => locker.Disable());
    }

    [Fact]
    public void A_disabled_locker_becomes_available_when_enabled()
    {
        var locker = new Locker(104, LockerSize.Oversize);

        locker.Disable();
        locker.Enable();

        Assert.True(locker.IsAvailable);
    }

    [Fact]
    public void An_available_locker_cannot_be_enabled()
    {
        var locker = new Locker(106, LockerSize.Oversize);
        
        Assert.Throws<InvalidOperationException>(() => locker.Enable());
        Assert.Equal(LockerStatus.Available, locker.Status);
    }

    // A small helper so several tests don't repeat the same two lines.
    private static Locker CreateOccupiedLocker()
    {
        var locker = new Locker(214, LockerSize.Medium);
        locker.Occupy();
        return locker;
    }
}