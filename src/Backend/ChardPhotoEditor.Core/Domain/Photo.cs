namespace ChardPhotoEditor.Core.Domain;

public sealed class Photo
{
    public Guid PhotoId { get; init; }
    public Guid OwnerUserId { get; init; }

    /// <summary>
    /// Immutable original image bytes. Never modified after upload (NFR3.1).
    /// </summary>
    public required byte[] OriginalImageData { get; init; }

    public required string OriginalContentType { get; init; }
    public required string OriginalFileName { get; init; }
    public DateTimeOffset UploadedAt { get; init; }

    /// <summary>
    /// Cached JPEG thumbnail/preview bytes (HEIC transcoded per BR8.4). Generated once at
    /// upload time; not regenerated on every edit — the library grid shows the original's
    /// thumbnail, per LIB-2's acceptance criteria about reflecting "last saved edit state"
    /// being a UI-level rendering concern handled by the RenderExport preview pipeline.
    /// </summary>
    public required byte[] ThumbnailData { get; init; }

    /// <summary>
    /// The current, last-saved edit state, kept in sync by EditEngine operations (BR7.6).
    /// </summary>
    public EditState CurrentEditState { get; init; } = EditState.Default;
}
