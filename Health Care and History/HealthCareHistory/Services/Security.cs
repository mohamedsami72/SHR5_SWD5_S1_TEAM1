using System.Security.Cryptography;
using System.Text;

namespace HealthCareHistory.Services;

public class CryptoService
{
    private readonly byte[] _key;
    private readonly byte[] _hashKey;

    public CryptoService(IConfiguration cfg)
    {
        _key = Convert.FromBase64String(cfg["Security:EncryptionKey"]!);
        _hashKey = Encoding.UTF8.GetBytes(cfg["Security:HashKey"]!);
    }

    public string HashId(string value)
    {
        using var h = new HMACSHA256(_hashKey);
        return Convert.ToHexString(h.ComputeHash(Encoding.UTF8.GetBytes(value.Trim().ToUpperInvariant())));
    }

    public byte[] Encrypt(byte[] data)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var cipher = new byte[data.Length];
        using var aes = new AesGcm(_key, 16);
        aes.Encrypt(nonce, data, cipher, tag);
        var result = new byte[12 + 16 + cipher.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, 12);
        Buffer.BlockCopy(tag, 0, result, 12, 16);
        Buffer.BlockCopy(cipher, 0, result, 28, cipher.Length);
        return result;
    }

    public byte[] Decrypt(byte[] blob)
    {
        var nonce = blob.AsSpan(0, 12).ToArray();
        var tag = blob.AsSpan(12, 16).ToArray();
        var cipher = blob.AsSpan(28).ToArray();
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(_key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return plain;
    }

    public string EncryptString(string s) => Convert.ToBase64String(Encrypt(Encoding.UTF8.GetBytes(s)));
    public string DecryptString(string b64) => Encoding.UTF8.GetString(Decrypt(Convert.FromBase64String(b64)));
}

public class PasswordService
{
    private const int Iterations = 100000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var h = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(h)}";
    }

    public bool Verify(string password, string stored)
    {
        var p = stored.Split('.');
        if (p.Length != 3 || !int.TryParse(p[0], out var it)) return false;
        var salt = Convert.FromBase64String(p[1]);
        var expected = Convert.FromBase64String(p[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, it, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    public static bool IsStrong(string? p) =>
        !string.IsNullOrEmpty(p) && p.Length >= 8 && p.Any(char.IsLetter) && p.Any(char.IsDigit);

    public static string RandomPassword(int len = 10)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        var sb = new StringBuilder();
        for (int i = 0; i < len; i++) sb.Append(chars[RandomNumberGenerator.GetInt32(chars.Length)]);
        
        sb[0] = 'A'; sb[1] = (char)('2' + RandomNumberGenerator.GetInt32(8));
        return sb.ToString();
    }

    public static string RandomToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    public static string RandomCode() => RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
}
