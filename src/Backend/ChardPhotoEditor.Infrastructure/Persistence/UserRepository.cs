using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Dapper;

namespace ChardPhotoEditor.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly SqlConnectionFactory _db;

    public UserRepository(SqlConnectionFactory db) => _db = db;

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        return await conn.QuerySingleOrDefaultAsync<User>(
            "SELECT UserId, Email, PasswordHash, CreatedAt, FailedLoginAttempts, LockedUntil FROM Users WHERE Email = @Email",
            new { Email = email });
    }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        return await conn.QuerySingleOrDefaultAsync<User>(
            "SELECT UserId, Email, PasswordHash, CreatedAt, FailedLoginAttempts, LockedUntil FROM Users WHERE UserId = @UserId",
            new { UserId = userId });
    }

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            @"INSERT INTO Users (UserId, Email, PasswordHash, CreatedAt, FailedLoginAttempts, LockedUntil)
              VALUES (@UserId, @Email, @PasswordHash, @CreatedAt, @FailedLoginAttempts, @LockedUntil)",
            user);
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            @"UPDATE Users SET FailedLoginAttempts = @FailedLoginAttempts, LockedUntil = @LockedUntil
              WHERE UserId = @UserId",
            user);
    }
}
