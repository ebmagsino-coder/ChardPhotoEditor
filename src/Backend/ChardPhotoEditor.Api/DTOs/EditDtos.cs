using System.ComponentModel.DataAnnotations;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Api.DTOs;

public sealed record CropRequest
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public AspectRatioLock AspectRatioLock { get; init; } = AspectRatioLock.FreeForm;
}

public sealed record RotateRequest
{
    [Required]
    public double AngleDegrees { get; init; }
}

public sealed record FlipRequest
{
    public bool? FlipHorizontal { get; init; }
    public bool? FlipVertical { get; init; }
}

public sealed record SetAdjustmentRequest
{
    [Required]
    public AdjustmentType Type { get; init; }
    [Required]
    public double Value { get; init; }
}

public sealed record ResetAdjustmentRequest
{
    [Required]
    public AdjustmentType Type { get; init; }
}

public sealed record ApplyPresetRequest
{
    [Required]
    public Guid PresetId { get; init; }
}

public sealed record SetPresetIntensityRequest
{
    [Required, Range(0, 100)]
    public double Intensity { get; init; }
}

public sealed record SavePresetRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }
}

public sealed record RenamePresetRequest
{
    [Required, MaxLength(100)]
    public required string NewName { get; init; }
}

public sealed record ExportPhotoRequest
{
    [Required]
    public required string Format { get; init; } // "jpeg", "png", "webp"
    [Range(1, 100)]
    public int Quality { get; init; } = 90;
}
