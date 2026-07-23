using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ChardPhotoEditor.Tests.Api;

/// <summary>
/// Custom WebApplicationFactory that replaces real SQL-backed repositories with in-memory
/// test doubles, enabling API-level integration tests to run without a database.
/// </summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection",
            "Server=fake;Database=fake;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True");

        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove real repository registrations and SqlConnectionFactory
            RemoveService<IUserRepository>(services);
            RemoveService<ISessionRepository>(services);
            RemoveService<IPhotoRepository>(services);
            RemoveService<IEditHistoryRepository>(services);
            RemoveService<IPresetRepository>(services);
            RemoveService<ChardPhotoEditor.Infrastructure.Persistence.SqlConnectionFactory>(services);

            // Register in-memory test doubles
            var users = new InMemoryUserRepo();
            var sessions = new InMemorySessionRepo();
            var photos = new InMemoryPhotoRepo();
            var history = new InMemoryEditHistoryRepo();
            var presets = new InMemoryPresetRepo();

            services.AddSingleton<IUserRepository>(users);
            services.AddSingleton<ISessionRepository>(sessions);
            services.AddSingleton<IPhotoRepository>(photos);
            services.AddSingleton<IEditHistoryRepository>(history);
            services.AddSingleton<IPresetRepository>(presets);
        });
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(T));
        if (descriptor is not null) services.Remove(descriptor);
    }

    // --- In-memory test doubles (shared across all tests using this factory) ---

    public sealed class InMemoryUserRepo : IUserRepository
    {
        public List<User> Store { get; } = new();
        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)));
        public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(u => u.UserId == userId));
        public Task AddAsync(User user, CancellationToken ct = default) { Store.Add(user); return Task.CompletedTask; }
        public Task UpdateAsync(User user, CancellationToken ct = default)
        { var idx = Store.FindIndex(u => u.UserId == user.UserId); if (idx >= 0) Store[idx] = user; return Task.CompletedTask; }
    }

    public sealed class InMemorySessionRepo : ISessionRepository
    {
        public List<Session> Store { get; } = new();
        public Task<Session?> GetByTokenAsync(string token, CancellationToken ct = default) =>
            Task.FromResult(Store.FirstOrDefault(s => s.Token == token));
        public Task AddAsync(Session session, CancellationToken ct = default) { Store.Add(session); return Task.CompletedTask; }
        public Task UpdateExpirationAsync(string token, DateTimeOffset newExpiresAt, CancellationToken ct = default)
        { var idx = Store.FindIndex(s => s.Token == token); if (idx >= 0) Store[idx] = Store[idx] with { ExpiresAt = newExpiresAt }; return Task.CompletedTask; }
        public Task DeleteAsync(string token, CancellationToken ct = default) { Store.RemoveAll(s => s.Token == token); return Task.CompletedTask; }
    }

    public sealed class InMemoryPhotoRepo : IPhotoRepository
    {
        public Dictionary<Guid, Photo> Store { get; } = new();
        public Task<Photo?> GetByIdAsync(Guid photoId, CancellationToken ct = default) => Task.FromResult(Store.GetValueOrDefault(photoId));
        public Task<IReadOnlyList<Photo>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Photo>>(Store.Values.Where(p => p.OwnerUserId == ownerUserId).ToList());
        public Task AddAsync(Photo photo, CancellationToken ct = default) { Store[photo.PhotoId] = photo; return Task.CompletedTask; }
        public Task UpdateCurrentEditStateAsync(Guid photoId, EditState newState, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid photoId, CancellationToken ct = default) { Store.Remove(photoId); return Task.CompletedTask; }
    }

    public sealed class InMemoryEditHistoryRepo : IEditHistoryRepository
    {
        private readonly List<EditHistoryEntry> _entries = new();
        public Task<IReadOnlyList<EditHistoryEntry>> GetHistoryAsync(Guid photoId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EditHistoryEntry>>(_entries.Where(e => e.PhotoId == photoId).OrderBy(e => e.SequenceNumber).ToList());
        public Task AppendAsync(EditHistoryEntry entry, CancellationToken ct = default)
        { for (int i = 0; i < _entries.Count; i++) if (_entries[i].PhotoId == entry.PhotoId && _entries[i].IsCurrentPosition) _entries[i] = _entries[i] with { IsCurrentPosition = false }; _entries.Add(entry); return Task.CompletedTask; }
        public Task TruncateAfterAsync(Guid photoId, int sequenceNumber, CancellationToken ct = default)
        { _entries.RemoveAll(e => e.PhotoId == photoId && e.SequenceNumber > sequenceNumber); return Task.CompletedTask; }
        public Task SetCurrentPositionAsync(Guid photoId, int? sequenceNumber, CancellationToken ct = default)
        { for (int i = 0; i < _entries.Count; i++) if (_entries[i].PhotoId == photoId) _entries[i] = _entries[i] with { IsCurrentPosition = _entries[i].SequenceNumber == sequenceNumber }; return Task.CompletedTask; }
    }

    public sealed class InMemoryPresetRepo : IPresetRepository
    {
        public Dictionary<Guid, Preset> Store { get; } = new();
        public Task<Preset?> GetByIdAsync(Guid presetId, CancellationToken ct = default) => Task.FromResult(Store.GetValueOrDefault(presetId));
        public Task<IReadOnlyList<Preset>> GetBuiltInPresetsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.IsBuiltIn).ToList());
        public Task<IReadOnlyList<Preset>> GetCustomPresetsByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.OwnerUserId == ownerUserId).ToList());
        public Task<IReadOnlyList<Preset>> GetVisiblePresetsAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.IsBuiltIn || p.OwnerUserId == userId).ToList());
        public Task AddAsync(Preset preset, CancellationToken ct = default) { Store[preset.PresetId] = preset; return Task.CompletedTask; }
        public Task RenameAsync(Guid presetId, string newName, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid presetId, CancellationToken ct = default) { Store.Remove(presetId); return Task.CompletedTask; }
    }
}
