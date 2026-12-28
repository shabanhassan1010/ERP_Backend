namespace ErpSystem.Infrastructure.Security;

// The section "Jwt" of the settings. Everything is in appsettings.json except SigningKey, which is a secret.
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
    public int SessionIdleHours { get; set; } = 3;    // without use
    public int SessionMaxHours { get; set; } = 12;    // from the password sign-in, even while working

    // The key is random bytes written as Base64. 32 bytes = 256 bits, the least that HMAC-SHA256 needs.
    public bool HasGoodSigningKey()
    {
        var buffer = new byte[SigningKey.Length];
        return Convert.TryFromBase64String(SigningKey, buffer, out var byteCount) && byteCount >= 32;
    }
}
