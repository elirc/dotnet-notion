using NetNotion.Domain.Auth;

namespace NetNotion.Application.Abstractions;

public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt);

public interface ITokenService
{
    AuthTokens CreateTokens(User user);
    string HashRefreshToken(string refreshToken);
}
