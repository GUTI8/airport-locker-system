using LockerSystem.Domain.Security;

namespace LockerSystem.Domain.Tests.Fakes;

/// <summary>A pretend hasher for tests only. Not secure, just predictable.</summary>
public sealed class FakePinHasher : IPinHasher
{
    public string Hash(Pin pin) => $"fake-hash:{pin.Value}";

    public bool Verify(Pin pin, string storedHash) => storedHash == Hash(pin);
}