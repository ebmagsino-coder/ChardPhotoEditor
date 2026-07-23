using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface IPhotoLibrary
{
    Task<Photo> UploadPhotoAsync(Guid userId, byte[] fileBytes, string fileName, string contentType, CancellationToken ct = default);
    Task<Photo?> GetPhotoAsync(Guid photoId, CancellationToken ct = default);
    Task<IReadOnlyList<Photo>> ListPhotosAsync(Guid userId, CancellationToken ct = default);
    Task DeletePhotoAsync(Guid photoId, CancellationToken ct = default);
    Task<byte[]> GetThumbnailAsync(Guid photoId, CancellationToken ct = default);
}
