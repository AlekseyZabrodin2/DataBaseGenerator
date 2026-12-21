using System;
using System.Security.Cryptography;
using System.Text;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Хеширование и проверка ключей доступа к лекциям (SHA-256 с солью).
    /// Сравнение без учёта регистра и крайних пробелов.
    /// </summary>
    public static class TopicKeyHasher
    {
        public const string Salt = "dbg-course-key-v1";

        public static string Compute(int topicNumber, string key)
        {
            var normalized = (key ?? string.Empty).Trim().ToUpperInvariant();
            var payload = $"{topicNumber}|{normalized}|{Salt}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static bool Verify(int topicNumber, string enteredKey, string expectedHash)
        {
            if (string.IsNullOrWhiteSpace(enteredKey) || string.IsNullOrWhiteSpace(expectedHash))
            {
                return false;
            }

            var actualHash = Compute(topicNumber, enteredKey);
            return string.Equals(actualHash, expectedHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
