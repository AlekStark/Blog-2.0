using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Blog.Utils;

public static class PasswordHasher
{
    // Генерация соли и хеша пароля
    public static (string Salt, string Hash) HashPassword(string password, int iterations = 100_000)
    {
        // Генерируем случайную соль (16 байт)
        byte[] saltBytes = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(saltBytes);
        }

        // Используем Convert.ToHexStringLower вместо BitConverter + Replace + ToLower
        string saltHex = Convert.ToHexStringLower(saltBytes);

        // Используем современный статический метод Pbkdf2
        byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            password: Encoding.UTF8.GetBytes(password),
            salt: saltBytes,
            iterations: iterations,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: 32 // 256 бит
        );

        // Используем Convert.ToHexStringLower
        string hashHex = Convert.ToHexStringLower(hashBytes);

        // Формат для хранения: алгоритм$итерации$соль$хеш
        string storedHash = $"pbkdf2_sha256${iterations}${saltHex}${hashHex}";
        return (saltHex, storedHash);
    }

    // Проверка пароля
    public static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2_sha256")
            return false;

        if (!int.TryParse(parts[1], out int iterations))
            return false;

        byte[] saltBytes = Enumerable.Range(0, parts[2].Length / 2)
            .Select(x => Convert.ToByte(parts[2].Substring(x * 2, 2), 16))
            .ToArray();

        byte[] expectedHashBytes = Enumerable.Range(0, parts[3].Length / 2)
            .Select(x => Convert.ToByte(parts[3].Substring(x * 2, 2), 16))
            .ToArray();

        // Используем современный статический метод Pbkdf2
        byte[] inputHashBytes = Rfc2898DeriveBytes.Pbkdf2(
            password: Encoding.UTF8.GetBytes(password),
            salt: saltBytes,
            iterations: iterations,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: 32
        );

        return CryptographicOperations.FixedTimeEquals(inputHashBytes, expectedHashBytes);
    }
}