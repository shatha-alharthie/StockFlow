using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using BCryptHasher = BCrypt.Net.BCrypt;

namespace StockFlow.BLL.Security;

public sealed class PasswordCodec
{
    private const int WorkFactor = 12;
    private const int LegacyIterations = 600_000;
    private const string BcryptAlphabet = "./ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    private readonly byte[] _operationSaltKey;

    public PasswordCodec(byte[] operationSaltKey)
    {
        if (operationSaltKey.Length < 32) throw new ArgumentException("Password salt key must be at least 32 bytes.");
        _operationSaltKey = operationSaltKey.ToArray();
    }

    public static void ValidateNewPassword(string password)
    {
        if (password is null || password.Length < 12 || password.Contains('\0') || Encoding.UTF8.GetByteCount(password) > 72)
            throw new ValidationException("Password must have at least 12 characters and at most 72 UTF-8 bytes, without NUL.");
    }

    // SQL fingerprints the password hash. A secret-keyed, unique per-operation salt
    // preserves retries without using a global fixed salt or storing plaintext passwords.
    public string HashForOperation(string password, string actor, string operationKey)
    {
        ValidateNewPassword(password);
        var material = Encoding.UTF8.GetBytes($"stockflow:user-create:bcrypt:v2:{actor}:{operationKey}");
        var salt = HMACSHA256.HashData(_operationSaltKey, material)[..16];
        return BCryptHasher.HashPassword(password, $"$2b${WorkFactor:00}${EncodeBcryptSalt(salt)}");
    }

    public static string HashRandom(string password)
    {
        ValidateNewPassword(password);
        return BCryptHasher.HashPassword(password, WorkFactor);
    }

    public static bool Verify(string password, string encoded)
    {
        if (string.IsNullOrEmpty(encoded) || password is null) return false;
        // Existing StockFlow PBKDF2 credentials can still log in; no automatic DB reset.
        if (encoded.StartsWith("sf1$", StringComparison.Ordinal)) return VerifyLegacy(password, encoded);
        if (!(encoded.StartsWith("$2a$", StringComparison.Ordinal) || encoded.StartsWith("$2b$", StringComparison.Ordinal) || encoded.StartsWith("$2y$", StringComparison.Ordinal))) return false;
        if (password.Contains('\0') || Encoding.UTF8.GetByteCount(password) > 72) return false;
        try { return BCryptHasher.Verify(password, encoded); }
        catch (BCrypt.Net.SaltParseException) { return false; }
        catch (ArgumentException) { return false; }
        catch (FormatException) { return false; }
    }

    private static bool VerifyLegacy(string password, string encoded)
    {
        var fields = encoded.Split('$');
        if (fields.Length != 4 || !int.TryParse(fields[1], out var iterations) || iterations != LegacyIterations) return false;
        try
        {
            var salt = Convert.FromBase64String(fields[2]);
            var expected = Convert.FromBase64String(fields[3]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException) { return false; }
    }

    // bcrypt uses a distinct Base64 alphabet, with no padding.
    private static string EncodeBcryptSalt(ReadOnlySpan<byte> bytes)
    {
        var result = new StringBuilder(22);
        int accumulator = 0, bits = 0;
        foreach (var value in bytes)
        {
            accumulator = (accumulator << 8) | value;
            bits += 8;
            while (bits >= 6)
            {
                bits -= 6;
                result.Append(BcryptAlphabet[(accumulator >> bits) & 63]);
            }
        }
        if (bits > 0) result.Append(BcryptAlphabet[(accumulator << (6 - bits)) & 63]);
        return result.ToString();
    }
}
