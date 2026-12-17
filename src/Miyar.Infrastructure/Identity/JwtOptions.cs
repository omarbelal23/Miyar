namespace Miyar.Infrastructure.Identity;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Miyar";

    public string Audience { get; set; } = "MiyarClients";

    /// <summary>Symmetric signing key. Must be at least 32 characters.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480;
}
