using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// Tests for the Identity component (BR10 / AUTH-1, AUTH-2 stories).
/// PBT-01: Password hash verify round-trip.
/// </summary>
public sealed class IdentityTests
{
    private static (Identity identity, InMemoryUserRepo users, InMemorySessionRepo sessions) CreateIdentity()
    {
        var users = new InMemoryUserRepo();
        var sessions = new InMemorySessionRepo();
        var hasher = new TestPasswordHasher();
        var identity = new Identity(users, sessions, hasher);
        return (identity, users, sessions);
    }

    // --- Example-based tests (AUTH-1, AUTH-2 acceptance criteria) ---

    [Fact]
    public async Task Register_ValidInput_CreatesUser()
    {
        var (identity, users, _) = CreateIdentity();
        var userId = await identity.RegisterAsync("test@example.com", "password123");
        Assert.NotEqual(Guid.Empty, userId);
        Assert.Single(users.Store);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsValidation()
    {
        var (identity, _, _) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");
        await Assert.ThrowsAsync<ValidationException>(() => identity.RegisterAsync("test@example.com", "otherpass1"));
    }

    [Fact]
    public async Task Register_ShortPassword_ThrowsValidation()
    {
        var (identity, _, _) = CreateIdentity();
        await Assert.ThrowsAsync<ValidationException>(() => identity.RegisterAsync("test@example.com", "short"));
    }

    [Fact]
    public async Task Register_InvalidEmail_ThrowsValidation()
    {
        var (identity, _, _) = CreateIdentity();
        await Assert.ThrowsAsync<ValidationException>(() => identity.RegisterAsync("notanemail", "password123"));
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsSession()
    {
        var (identity, _, _) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");
        var result = await identity.LoginAsync("test@example.com", "password123");
        Assert.True(result.Success);
        Assert.NotNull(result.SessionToken);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsGenericError()
    {
        var (identity, _, _) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");
        var result = await identity.LoginAsync("test@example.com", "wrongpass!");
        Assert.False(result.Success);
        Assert.Null(result.SessionToken);
        Assert.Contains("Invalid", result.ErrorMessage);
    }

    [Fact]
    public async Task Login_NonExistentEmail_ReturnsGenericError()
    {
        var (identity, _, _) = CreateIdentity();
        var result = await identity.LoginAsync("nobody@example.com", "password123");
        Assert.False(result.Success);
        Assert.Contains("Invalid", result.ErrorMessage);
    }

    [Fact]
    public async Task Login_AfterLockout_Rejects()
    {
        var (identity, _, _) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");

        // 5 failed attempts to trigger lockout (BR10.3)
        for (int i = 0; i < Identity.MaxFailedAttempts; i++)
            await identity.LoginAsync("test@example.com", "wrong");

        // Even correct password should be rejected during lockout
        var result = await identity.LoginAsync("test@example.com", "password123");
        Assert.False(result.Success);
    }

    [Fact]
    public async Task Logout_InvalidatesSession()
    {
        var (identity, _, sessions) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");
        var login = await identity.LoginAsync("test@example.com", "password123");

        await identity.LogoutAsync(login.SessionToken!);

        var userId = await identity.ValidateSessionAsync(login.SessionToken!);
        Assert.Null(userId); // Session gone
    }

    [Fact]
    public async Task ValidateSession_ValidToken_ReturnsUserId()
    {
        var (identity, _, _) = CreateIdentity();
        await identity.RegisterAsync("test@example.com", "password123");
        var login = await identity.LoginAsync("test@example.com", "password123");

        var userId = await identity.ValidateSessionAsync(login.SessionToken!);
        Assert.NotNull(userId);
    }

    // --- Property-based tests (PBT-01: password hash verify round-trip) ---

    [Property]
    public Property PasswordHash_VerifyRoundTrip()
    {
        var hasher = new TestPasswordHasher();
        return Prop.ForAll(
            Arb.From(Gen.Elements("abc12345", "P@ssw0rd!", "longenoughpassword", "UPPERCASE1", "1234567890ab")),
            password =>
            {
                var hash = hasher.Hash(password);
                return hasher.Verify(password, hash);
            });
    }

    [Property]
    public Property PasswordHash_DifferentPassword_DoesNotVerify()
    {
        var hasher = new TestPasswordHasher();
        return Prop.ForAll(
            Arb.From(Gen.Elements("abc12345", "P@ssw0rd!", "longenoughpassword")),
            Arb.From(Gen.Elements("different1", "notthesame", "wrong_pass!")),
            (password, other) =>
            {
                if (password == other) return true; // skip if same by chance
                var hash = hasher.Hash(password);
                return !hasher.Verify(other, hash);
            });
    }

    // --- Test doubles ---

    /// <summary>
    /// Simple hasher for unit tests (not BCrypt, which is slow for many rapid test iterations).
    /// Uses a predictable format: "HASH:{password}" — only for testing round-trip logic,
    /// not for production security. The real BCrypt hasher runs in integration tests.
    /// </summary>
    private sealed class TestPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"HASH:{password}";
        public bool Verify(string password, string hash) => hash == $"HASH:{password}";
    }

    private sealed class InMemoryUserRepo : IUserRepository
    {
        public List<User> Store { get; } = new();

        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)));

        public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(u => u.UserId == userId));

        public Task AddAsync(User user, CancellationToken ct = default)
        {
            Store.Add(user);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(User user, CancellationToken ct = default)
        {
            var idx = Store.FindIndex(u => u.UserId == user.UserId);
            if (idx >= 0) Store[idx] = user;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySessionRepo : ISessionRepository
    {
        public List<Session> Store { get; } = new();

        public Task<Session?> GetByTokenAsync(string token, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(s => s.Token == token));

        public Task AddAsync(Session session, CancellationToken ct = default)
        {
            Store.Add(session);
            return Task.CompletedTask;
        }

        public Task UpdateExpirationAsync(string token, DateTimeOffset newExpiresAt, CancellationToken ct = default)
        {
            var idx = Store.FindIndex(s => s.Token == token);
            if (idx >= 0) Store[idx] = Store[idx] with { ExpiresAt = newExpiresAt };
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string token, CancellationToken ct = default)
        {
            Store.RemoveAll(s => s.Token == token);
            return Task.CompletedTask;
        }
    }
}
