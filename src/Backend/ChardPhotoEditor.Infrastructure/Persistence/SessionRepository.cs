using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Dapper;

namespace ChardPhotoEditor.Infrastructure.Persistence;

public sealed class SessionRepository : ISessionRepository
{
    private readonly SqlConnectionFactory _db;

    public SessionRepository(SqlConnectionFactory db) => _db = db;

    public async Task<Session?> GetByTokenAsync(string token, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        return await conn.QuerySingleOrDefaultAsync<Session>(
            "SELECT Token, UserId, ExpiresAt FROM Sessions WHERE Token = @Token",
            new { Token = token });
    }

    public async Task AddAsync(Session session, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            "INSERT INTO Sessions (Token, UserId, ExpiresAt) VALUES (@Token, @UserId, @ExpiresAt)",
            session);
    }

    public async Task UpdateExpirationAsync(string token, DateTimeOffset newExpiresAt, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            "UPDATE Sessions SET ExpiresAt = @ExpiresAt WHERE Token = @Token",
            new { Token = token, ExpiresAt = newExpiresAt });
    }

    public async Task DeleteAsync(string token, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync("DELETE FROM Sessions WHERE Token = @Token", new { Token = token });
    }
}
