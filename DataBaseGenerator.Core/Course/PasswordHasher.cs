using System;
using System.Security.Cryptography;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Хеширование паролей студентов: PBKDF2 (SHA-256) с солью.
    /// Открытый пароль нигде не сохраняется.
    /// </summary>
    public static class PasswordHasher
    {
        public const int Iterations = 100_000;

        public const int SaltSize = 16;

        public const int HashSize = 32;

        public static byte[] CreateSalt()
        {
            return RandomNumberGenerator.GetBytes(SaltSize);
        }

        public static byte[] Hash(string password, byte[] salt)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));
            if (salt == null) throw new ArgumentNullException(nameof(salt));

            return Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        }

        public static bool Verify(string password, byte[] salt, byte[] expectedHash)
        {
            if (expectedHash == null || expectedHash.Length == 0) return false;

            var actual = Hash(password ?? string.Empty, salt);
            return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
        }
    }
}
