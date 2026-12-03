using System.Security.Cryptography;

namespace ReceivingSystem.Bll.Security;

/// <summary>
/// PBKDF2 (SHA-256) з випадковою сіллю. Повільний алгоритм ускладнює підбір пароля за викраденим хешем.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public (string Hash, string Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string salt, string expectedHash)
    {
        if (string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(expectedHash))
        {
            return false;
        }

        var hash = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), Iterations, HashAlgorithmName.SHA256, HashSize);
        // Порівняння за сталий час: тривалість не підказує, скільки байтів збіглося
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(expectedHash));
    }
}
