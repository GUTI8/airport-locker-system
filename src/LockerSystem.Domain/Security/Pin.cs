namespace LockerSystem.Domain.Security;

/// <summary>
/// A 6-digit PIN typed by the customer. It can't exist unless it's valid.
/// </summary>
public sealed record Pin
{
    public const int Length = 6;

    public Pin(string value)
    {
        if (value is null || value.Length != Length || !value.All(char.IsAsciiDigit))
        {
            throw new ArgumentException($"PIN must be exactly {Length} digits.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    // Never show the real PIN if this object is printed or logged.
    public override string ToString() => "******";
}