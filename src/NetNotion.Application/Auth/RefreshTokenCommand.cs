using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;

namespace NetNotion.Application.Auth;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenCommandHandler(IAppDbContext db, ITokenService tokens, IClock clock) : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken)
            ?? throw new NotFoundException("Refresh token not found.");

        if (!stored.IsActive(clock.UtcNow))
        {
            throw new ForbiddenException("Refresh token is no longer active.");
        }

        var user = await db.Users.SingleAsync(x => x.Id == stored.UserId, cancellationToken);
        stored.Revoke(clock.UtcNow);

        var issued = tokens.CreateTokens(user);
        db.RefreshTokens.Add(new NetNotion.Domain.Auth.RefreshToken(user.Id, tokens.HashRefreshToken(issued.RefreshToken), clock.UtcNow.AddDays(30)));
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(user.Id, user.Email, user.DisplayName, issued.AccessToken, issued.RefreshToken, issued.AccessTokenExpiresAt);
    }
}
