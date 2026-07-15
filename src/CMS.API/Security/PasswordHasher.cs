using System.Security.Cryptography;
using System.Text;

namespace CMS.API.Security;

/// <summary>
/// SHA-256 password hashing that matches how AppUser passwords are stored: the UTF-8
/// bytes of the password hashed with SHA-256 and rendered as lowercase hex.
/// </summary>
public static class PasswordHasher
{
    /// <summary>Hash a plaintext password to lowercase hex (matches the stored format).</summary>
    public static string Hash(string password)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>True when <paramref name="password"/> hashes to the stored hash (case-insensitive hex).</summary>
    public static bool Verify(string password, string storedHash) =>
        !string.IsNullOrEmpty(storedHash)
        && string.Equals(Hash(password), storedHash, StringComparison.OrdinalIgnoreCase);
}
