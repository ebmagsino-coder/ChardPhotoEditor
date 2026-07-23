using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Implements the Identity component: registration, login/logout, session validation,
/// and brute-force lockout, per business-rules.md BR9/BR10 (custom-built auth per
/// NFR Requirements decision, not ASP.NET Core Identity).
/// </summary>
public sealed partial class Identity : IIdentity
{
    public const int MinPasswordLength = 8;
    public const int MaxFailedAttempts = 5; // BR10.3
    public static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan SessionSlidingExpiration = TimeSpan.FromDays(7); // BR10.1

    private readonly IUserRepository _users;
    private readonly ISessionRepository _sessions;
    private readonly IPasswordHasher _hasher;

    public Identity(IUserRepository users, ISessionRepository sessions, IPasswordHasher hasher)
    {
        _users = users;
        _sessions = sessions;
        _hasher = hasher;
    }

    public async Task<Guid> RegisterAsync(string email, string password, CancellationToken ct = default)
    {
        if (!IsValidEmail(email))
            throw new ValidationException("A valid email address is required.");

        if (password is null || password.Length < MinPasswordLength)
            throw new ValidationException($"Password must be at least {MinPasswordLength} characters.");

        var existing = await _users.GetByEmailAsync(email, ct);
        if (existing is not null)
            throw new ValidationException("An account with this email already exists.");

        var user = new User
        {
            UserId = Guid.NewGuid(),
            Email = email,
            PasswordHash = _hasher.Hash(password), // BR10.4: adaptive hash, never plaintext
            CreatedAt = DateTimeOffset.UtcNow,
            FailedLoginAttempts = 0,
            LockedUntil = null
        };

        await _users.AddAsync(user, ct);
        return user.UserId;
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await _users.GetByEmailAsync(email, ct);

        // Generic error message regardless of which field was wrong, to avoid leaking
        // account existence (matches AUTH-2 acceptance criteria).
        const string genericError = "Invalid email or password.";

        if (user is null)
            return new LoginResult(false, null, genericError);

        // BR10.3: check lockout state BEFORE verifying credentials.
        if (user.LockedUntil is { } lockedUntil && lockedUntil > DateTimeOffset.UtcNow)
            return new LoginResult(false, null, genericError);

        var passwordValid = _hasher.Verify(password, user.PasswordHash);
        if (!passwordValid)
        {
            await RecordFailedAttemptAsync(user, ct);
            return new LoginResult(false, null, genericError);
        }

        // Successful login resets the failed-attempt counter.
        await _users.UpdateAsync(user with { FailedLoginAttempts = 0, LockedUntil = null }, ct);

        var session = new Session
        {
            Token = GenerateSecureToken(),
            UserId = user.UserId,
            ExpiresAt = DateTimeOffset.UtcNow.Add(SessionSlidingExpiration)
        };
        await _sessions.AddAsync(session, ct);

        return new LoginResult(true, session.Token, null);
    }

    public Task LogoutAsync(string sessionToken, CancellationToken ct = default) =>
        _sessions.DeleteAsync(sessionToken, ct); // BR10.2: immediate server-side invalidation.

    public async Task<Guid?> ValidateSessionAsync(string sessionToken, CancellationToken ct = default)
    {
        var session = await _sessions.GetByTokenAsync(sessionToken, ct);
        if (session is null || session.ExpiresAt <= DateTimeOffset.UtcNow)
            return null;

        // BR10.1: sliding expiration — any authenticated request resets the countdown.
        await _sessions.UpdateExpirationAsync(sessionToken, DateTimeOffset.UtcNow.Add(SessionSlidingExpiration), ct);
        return session.UserId;
    }

    private async Task RecordFailedAttemptAsync(User user, CancellationToken ct)
    {
        var attempts = user.FailedLoginAttempts + 1;
        DateTimeOffset? lockedUntil = attempts >= MaxFailedAttempts
            ? DateTimeOffset.UtcNow.Add(LockoutDuration)
            : user.LockedUntil;

        await _users.UpdateAsync(user with { FailedLoginAttempts = attempts, LockedUntil = lockedUntil }, ct);
    }

    private static string GenerateSecureToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && EmailRegex().IsMatch(email);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
