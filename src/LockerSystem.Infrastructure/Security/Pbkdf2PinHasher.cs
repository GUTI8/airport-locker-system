using System.Security.Cryptography;
using LockerSystem.Domain.Security;

namespace LockerSystem.Infrastructure.Security;

/// <summary>
/// Hashes PINs with PBKDF2 (SHA-256), a random salt and many iterations.
/// Stored format: "iterations.salt.hash" (salt and hash in Base64).
/// </summary>
public sealed class Pbkdf2PinHasher : IPinHasher
{
    public const int DefaultIterations = 600_000;   // OWASP recommendation for PBKDF2-SHA256
    private const int MinimumIterations = 1_000;
    private const int SaltSize = 16;                // bytes (128 bits)
    private const int HashSize = 32;                // bytes (256 bits)
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    private readonly int _iterations;

    public Pbkdf2PinHasher(int iterations = DefaultIterations)
    {
        if (iterations < MinimumIterations)
        {
            throw new ArgumentOutOfRangeException(
                nameof(iterations), $"Use at least {MinimumIterations} iterations.");
        }

        _iterations = iterations;
    }

    public string Hash(Pin pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(pin.Value, salt, _iterations, Algorithm, HashSize);

        return $"{_iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(Pin pin, string storedHash)
    {
        // 1. Split the stored text back into its three parts.
        var parts = storedHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations) || iterations < 1)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expectedHash = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;   // the stored text is damaged or not one of our hashes
        }

        // 2. Hash the typed PIN with the SAME salt and iteration count.
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            pin.Value, salt, iterations, Algorithm, expectedHash.Length);

        // 3. Compare safely (same time whatever the result).
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}