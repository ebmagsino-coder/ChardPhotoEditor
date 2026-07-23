namespace ChardPhotoEditor.Core.Domain;

/// <summary>
/// A crop region expressed in pixels, relative to the image AFTER rotation/flip
/// has been applied (per business-rules.md BR2.2).
/// </summary>
public sealed record CropRegion
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public AspectRatioLock AspectRatioLock { get; init; } = AspectRatioLock.FreeForm;
}
