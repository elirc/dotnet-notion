using NetNotion.Domain.Common;

namespace NetNotion.Domain.Auth;

public sealed class User : AuditableEntity
{
    private User() { }

    public User(string email, string displayName, string passwordHash)
    {
        Email = NormalizeEmail(email);
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? throw new DomainException("Display name is required.") : displayName.Trim();
        PasswordHash = string.IsNullOrWhiteSpace(passwordHash) ? throw new DomainException("Password hash is required.") : passwordHash;
    }

    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            throw new DomainException("A valid email is required.");
        }

        return email.Trim().ToLowerInvariant();
    }
}
