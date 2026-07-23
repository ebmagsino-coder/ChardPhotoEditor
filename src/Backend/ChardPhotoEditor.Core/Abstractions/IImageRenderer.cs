using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public enum ExportFormat
{
    Jpeg,
    Png,
    WebP
}

public sealed record RenderOptions(ExportFormat Format, int Quality = 90, int? MaxDimension = null);

/// <summary>
/// Renders an edit state against original image bytes. Implemented in Infrastructure using SkiaSharp.
/// Applies the fixed pipeline order per BR2.1: rotate/flip -> crop -> adjustments.
/// </summary>
public interface IImageRenderer
{
    Task<byte[]> RenderFinalAsync(byte[] originalImageData, EditState editState, RenderOptions options, CancellationToken ct = default);

    /// <summary>Generates a JPEG thumbnail/preview from the original image data (transcodes HEIC as needed, BR8.4).</summary>
    Task<byte[]> GenerateThumbnailAsync(byte[] originalImageData, string originalContentType, CancellationToken ct = default);

    /// <summary>Returns the pixel dimensions of the given image data without fully rendering it.</summary>
    Task<(int Width, int Height)> GetImageDimensionsAsync(byte[] imageData, CancellationToken ct = default);
}
