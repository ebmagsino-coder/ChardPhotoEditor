using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface IPresetRepository
{
    Task<Preset?> GetByIdAsync(Guid presetId, CancellationToken ct = default);

    /// <summary>All built-in presets (cached at a higher layer per nfr-design-patterns.md caching pattern).</summary>
    Task<IReadOnlyList<Preset>> GetBuiltInPresetsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Preset>> GetCustomPresetsByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);

    /// <summary>All presets visible to a user: built-in + their own custom presets (used for name-collision checks, BR6.2).</summary>
    Task<IReadOnlyList<Preset>> GetVisiblePresetsAsync(Guid userId, CancellationToken ct = default);

    Task AddAsync(Preset preset, CancellationToken ct = default);
    Task RenameAsync(Guid presetId, string newName, CancellationToken ct = default);
    Task DeleteAsync(Guid presetId, CancellationToken ct = default);
}
