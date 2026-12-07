namespace LockerSystem.Domain.Security;

/// <summary>
/// Turns a PIN into a one-way hash, and checks a PIN against a stored hash.
/// The Domain only knows this contract; Infrastructure provides the real version.
/// </summary>
public interface IPinHasher
{
    string Hash(Pin pin);

    bool Verify(Pin pin, string storedHash);
}