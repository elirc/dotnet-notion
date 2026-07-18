using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NetNotion.Application.Abstractions;
using NetNotion.Domain.Auth;

namespace NetNotion.Infrastructure.Auth;

public sealed class TokenService(IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    public AuthTokens CreateTokens(User user)
    {
        var jwt = options.Value;
        var expires = clock.UtcNow.AddMinutes(jwt.AccessTokenMinutes);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            jwt.Issuer,
            jwt.Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("name", user.DisplayName)
            ],
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        return new AuthTokens(new JwtSecurityTokenHandler().WriteToken(token), Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), expires);
    }

    public string HashRefreshToken(string refreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(bytes);
    }
}
