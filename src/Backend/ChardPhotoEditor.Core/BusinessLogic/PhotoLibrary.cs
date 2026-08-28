using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Implements the PhotoLibrary component: upload validation, storage, thumbnail
/// generation, listing, and deletion (per business-rules.md BR8).
/// </summary>
public sealed class PhotoLibrary : IPhotoLibrary
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/heic", "image/heif"
    };

    public const long MaxFileSizeBytes = 25L * 1024 * 1024; // BR8.2: 25 MB
    public const int MaxDimension = 8000; // BR8.3: 8000x8000 px

    private readonly IPhotoRepository _photos;
    private readonly IImageRenderer _renderer;

    public PhotoLibrary(IPhotoRepository photos, IImageRenderer renderer)
    {
        _photos = photos;
        _renderer = renderer;
    }

    public async Task<Photo> UploadPhotoAsync(Guid userId, byte[] fileBytes, string fileName, string contentType, CancellationToken ct = default)
    {
        if (fileBytes.Length == 0)
            throw new ValidationException("Uploaded file is empty.");

        if (fileBytes.LongLength > MaxFileSizeBytes)
            throw new ValidationException($"File exceeds the maximum allowed size of {MaxFileSizeBytes / (1024 * 1024)} MB."); // BR8.2

        var detectedType = DetectContentType(fileBytes);
        if (detectedType is null || !AllowedContentTypes.Contains(detectedType))
            throw new ValidationException("Unsupported or unrecognized image format."); // BR8.1: magic-byte validation, not just extension

        // Thumbnail generation also enforces the maximum dimension (BR8.3), since it must
        // decode the image anyway.
        byte[] thumbnail;
        try
        {
            thumbnail = await _renderer.GenerateThumbnailAsync(fileBytes, detectedType, ct);
        }
        catch (Exception ex)
        {
            // The renderer has no HEIF decoder, so HEIC/HEIF passes magic-byte validation
            // but fails at decode with an opaque "codec" error. Surface something actionable.
            if (detectedType is "image/heic" or "image/heif")
                throw new ValidationException(
                    "HEIC/HEIF photos aren't supported yet. On iPhone, either set " +
                    "Settings > Camera > Formats to \"Most Compatible\" so new photos are JPEG, " +
                    "or share/export this photo as JPEG before uploading.");

            throw new ValidationException($"Unable to process image ({detectedType}): {ex.Message}");
        }

        var photo = new Photo
        {
            PhotoId = Guid.NewGuid(),
            OwnerUserId = userId,
            OriginalImageData = fileBytes,
            OriginalContentType = detectedType,
            OriginalFileName = fileName,
            UploadedAt = DateTimeOffset.UtcNow,
            ThumbnailData = thumbnail,
            CurrentEditState = EditState.Default
        };

        await _photos.AddAsync(photo, ct);
        return photo;
    }

    public Task<Photo?> GetPhotoAsync(Guid photoId, CancellationToken ct = default) =>
        _photos.GetByIdAsync(photoId, ct);

    public Task<IReadOnlyList<Photo>> ListPhotosAsync(Guid userId, CancellationToken ct = default) =>
        _photos.ListByOwnerAsync(userId, ct);

    public Task DeletePhotoAsync(Guid photoId, CancellationToken ct = default) =>
        _photos.DeleteAsync(photoId, ct); // Cascade delete of edit history is a repository/schema concern.

    public async Task<byte[]> GetThumbnailAsync(Guid photoId, CancellationToken ct = default)
    {
        var photo = await _photos.GetByIdAsync(photoId, ct)
            ?? throw new NotFoundException($"Photo '{photoId}' not found.");
        return photo.ThumbnailData;
    }

    /// <summary>
    /// Detects the actual image format via magic bytes (file signature), per SECURITY-05/SECURITY-09 —
    /// never trust a client-supplied Content-Type header or file extension alone.
    /// </summary>
    private static string? DetectContentType(byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return "image/jpeg";

        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
            return "image/png";

        if (data.Length >= 12 && data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
            return "image/webp";

        // HEIC/HEIF: ISO base media file format box "ftyp" at offset 4, with a heic/heif/mif1 brand.
        if (data.Length >= 12 && data[4] == 0x66 && data[5] == 0x74 && data[6] == 0x79 && data[7] == 0x70)
        {
            var brand = System.Text.Encoding.ASCII.GetString(data, 8, 4);
            if (brand is "heic" or "heix" or "hevc" or "hevx" or "mif1" or "msf1")
                return "image/heic";
        }

        return null;
    }
}
