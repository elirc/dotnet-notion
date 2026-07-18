namespace NetNotion.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "NetNotion";
    public string Audience { get; init; } = "NetNotion";
    public string SigningKey { get; init; } = "dev-only-change-me-dev-only-change-me";
    public int AccessTokenMinutes { get; init; } = 30;
}
