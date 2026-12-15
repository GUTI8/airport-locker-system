using LockerSystem.Domain.Lockers;
using LockerSystem.Domain.Rentals;
using LockerSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace LockerSystem.Infrastructure.Tests.Persistence;

public class DbContextModelTests
{
    private readonly ITestOutputHelper _output;

    // xUnit gives us this helper so tests can print text into the test results.
    public DbContextModelTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void A_locker_is_identified_by_its_number()
    {
        using var context = CreateContext();
        var locker = context.Model.FindEntityType(typeof(Locker))!;

        var keyProperty = locker.FindPrimaryKey()!.Properties.Single();

        Assert.Equal(nameof(Locker.Number), keyProperty.Name);
    }

    [Fact]
    public void Locker_status_is_stored_as_text()
    {
        using var context = CreateContext();
        var status = context.Model.FindEntityType(typeof(Locker))!
            .FindProperty(nameof(Locker.Status))!;

        Assert.Equal(typeof(string), status.GetProviderClrType());
    }

    [Fact]
    public void Money_is_stored_with_two_decimal_places()
    {
        using var context = CreateContext();
        var amountPaid = context.Model.FindEntityType(typeof(Rental))!
            .FindProperty(nameof(Rental.AmountPaid))!;

        Assert.Equal(2, amountPaid.GetScale());
    }

    [Fact]
    public void A_rental_points_to_its_locker()
    {
        using var context = CreateContext();
        var rental = context.Model.FindEntityType(typeof(Rental))!;

        var foreignKey = rental.GetForeignKeys().Single();

        Assert.Equal(typeof(Locker), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Calculated_properties_are_not_stored()
    {
        using var context = CreateContext();
        var rental = context.Model.FindEntityType(typeof(Rental))!;

        Assert.Null(rental.FindProperty(nameof(Rental.IsActive)));
        Assert.Null(rental.FindProperty(nameof(Rental.IsPinBlocked)));
    }

    [Fact]
    public void Show_the_sql_that_creates_the_tables()
    {
        using var context = CreateContext();

        var sql = context.Database.GenerateCreateScript();
        _output.WriteLine(sql);   // read it in Rider's test output!

        Assert.Contains("CREATE TABLE lockers", sql);
        Assert.Contains("CREATE TABLE rentals", sql);
    }

    [Fact]
    public void A_pin_hash_is_required_and_at_most_200_characters()
    {
        using var context = CreateContext();
        var pinHash = context.Model.FindEntityType(typeof(Rental))!
            .FindProperty(nameof(Rental.PinHash))!;
        
        Assert.False(pinHash.IsNullable);
        Assert.Equal(200, pinHash.GetMaxLength());
    }
    // No real database needed: EF builds the model "on paper".
    private static LockerSystemDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<LockerSystemDbContext>()
            .UseNpgsql("Host=not-used")
            .Options;

        return new LockerSystemDbContext(options);
    }
}