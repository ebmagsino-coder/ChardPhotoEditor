using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface ISessionRepository
{
    Task<Session?> GetByTokenAsync(string token, CancellationToken ct = default);
    Task AddAsync(Session session, CancellationToken ct = default);
    Task UpdateExpirationAsync(string token, DateTimeOffset newExpiresAt, CancellationToken ct = default);
    Task DeleteAsync(string token, CancellationToken ct = default);
}
