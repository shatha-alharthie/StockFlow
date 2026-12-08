using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using StockFlow.BLL.Security;
using Xunit;

namespace StockFlow.UnitTests;

public class PasswordTests
{
    [Fact]
    public void RandomBcryptHashesVerifyAndUseDistinctSalts()
    {
        const string password = "test-password-123";
        var a = PasswordCodec.HashRandom(password);
        var b = PasswordCodec.HashRandom(password);
        Assert.NotEqual(a, b);
        Assert.True(PasswordCodec.Verify(password, a));
        Assert.False(PasswordCodec.Verify("incorrect-password", a));
    }

    [Fact]
    public void LegacyPbkdf2CredentialsStillVerify()
    {
        const string password = "legacy-test-password";
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);
        var encoded = $"sf1$600000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        Assert.True(PasswordCodec.Verify(password, encoded));
        Assert.False(PasswordCodec.Verify("wrong-password", encoded));
    }

    [Fact]
    public void BcryptLimitIsMeasuredInUtf8Bytes()
    {
        Assert.Throws<ValidationException>(() => PasswordCodec.HashRandom(new string('a', 73)));
        Assert.Throws<ValidationException>(() => PasswordCodec.HashRandom(new string('é', 37)));
        Assert.Throws<ValidationException>(() => PasswordCodec.HashRandom("long-enough\0password"));
        Assert.Throws<ValidationException>(() => PasswordCodec.HashRandom("too-short"));
        PasswordCodec.ValidateNewPassword(new string('é', 36));
    }
}
