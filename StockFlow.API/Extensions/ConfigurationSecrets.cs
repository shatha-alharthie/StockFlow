namespace StockFlow.API.Extensions;

internal static class ConfigurationSecrets
{
    public static byte[] ReadSecret(IConfiguration configuration, string name)
    {
        var raw = configuration[name];
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException($"Configure {name} with a Base64-encoded secret of at least 32 random bytes.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(raw); }
        catch (FormatException) { throw new InvalidOperationException($"{name} must be Base64 encoded."); }
        if (bytes.Length < 32) throw new InvalidOperationException($"{name} is too short.");
        return bytes;
    }
}
