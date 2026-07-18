using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Domain.Auth;

namespace NetNotion.Application.Auth;

public sealed record RegisterCommand(string Email, string DisplayName, string Password) : IRequest<AuthResponse>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Password).MinimumLength(10).MaximumLength(200);
    }
}

public sealed class RegisterCommandHandler(IAppDbContext db, ITokenService tokens, IClock clock) : IRequestHandler<RegisterCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(x => x.Email == email, cancellationToken))
        {
            throw new InvalidOperationException("A user with that email already exists.");
        }

        var user = new User(email, request.DisplayName, BCrypt.Net.BCrypt.HashPassword(request.Password));
        db.Users.Add(user);

        var issued = tokens.CreateTokens(user);
        db.RefreshTokens.Add(new RefreshToken(user.Id, tokens.HashRefreshToken(issued.RefreshToken), clock.UtcNow.AddDays(30)));
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(user.Id, user.Email, user.DisplayName, issued.AccessToken, issued.RefreshToken, issued.AccessTokenExpiresAt);
    }
}
