using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Auth;

namespace NetNotion.Application.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler(IAppDbContext db, ITokenService tokens, IClock clock) : IRequestHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, cancellationToken)
            ?? throw new NotFoundException("Invalid email or password.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new NotFoundException("Invalid email or password.");
        }

        var issued = tokens.CreateTokens(user);
        db.RefreshTokens.Add(new RefreshToken(user.Id, tokens.HashRefreshToken(issued.RefreshToken), clock.UtcNow.AddDays(30)));
        await db.SaveChangesAsync(cancellationToken);
        return new AuthResponse(user.Id, user.Email, user.DisplayName, issued.AccessToken, issued.RefreshToken, issued.AccessTokenExpiresAt);
    }
}
