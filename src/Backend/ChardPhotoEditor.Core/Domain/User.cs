namespace ChardPhotoEditor.Core.Domain;

public sealed record User
{
    public Guid UserId { get; init; }
    public required string Email { get; init; }

    /// <summary>
    /// BCrypt adaptive hash of the user's password. Never store or log the plaintext password (SECURITY-12).
    /// </summary>
    public required string PasswordHash { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Count of consecutive failed login attempts, for brute-force lockout (BR10.3).</summary>
    public int FailedLoginAttempts { get; init; }

    /// <summary>If set and in the future, login attempts are rejected regardless of credentials (BR10.3).</summary>
    public DateTimeOffset? LockedUntil { get; init; }
}
