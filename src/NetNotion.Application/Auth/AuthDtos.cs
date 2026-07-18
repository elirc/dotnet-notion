namespace NetNotion.Application.Auth;

public sealed record AuthResponse(Guid UserId, string Email, string DisplayName, string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt);
