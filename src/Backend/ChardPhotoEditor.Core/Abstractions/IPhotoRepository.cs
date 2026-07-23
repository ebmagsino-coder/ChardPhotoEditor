using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface IPhotoRepository
{
    Task<Photo?> GetByIdAsync(Guid photoId, CancellationToken ct = default);
    Task<IReadOnlyList<Photo>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);
    Task AddAsync(Photo photo, CancellationToken ct = default);
    Task UpdateCurrentEditStateAsync(Guid photoId, EditState newState, CancellationToken ct = default);
    Task DeleteAsync(Guid photoId, CancellationToken ct = default);
}
