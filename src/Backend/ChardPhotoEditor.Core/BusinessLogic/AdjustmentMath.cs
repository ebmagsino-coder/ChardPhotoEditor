using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Pure adjustment-value math, isolated for property-based testing (PBT-01 clamping invariant).
/// </summary>
public static class AdjustmentMath
{
    public const double MinValue = -100.0;
    public const double MaxValue = 100.0;
    public const double DefaultValue = 0.0;

    // BR12.2: PortraitBlur uses [0, 100] instead of the standard [-100, 100] — there is no
    // meaningful "negative blur" direction.
    public const double PortraitBlurMinValue = 0.0;
    public const double PortraitBlurMaxValue = 100.0;

    /// <summary>
    /// Clamps a value to the valid range for the given adjustment type. Per BR1.2/BR12.1,
    /// out-of-range input is always clamped silently — never rejected.
    /// </summary>
    public static double Clamp(AdjustmentType type, double value) => type switch
    {
        AdjustmentType.PortraitBlur => Math.Clamp(value, 0, 100),
        AdjustmentType.BlurCenterX => Math.Clamp(value, 0, 100),
        AdjustmentType.BlurCenterY => Math.Clamp(value, 0, 100),
        AdjustmentType.NoiseReduction => Math.Clamp(value, 0, 100),
        _ => Math.Clamp(value, MinValue, MaxValue)
    };

    /// <summary>Backward-compatible overload for the standard [-100, 100] range (used by tests and callers not type-specific).</summary>
    public static double Clamp(double value) =>
        Math.Clamp(value, MinValue, MaxValue);

    public static (double Min, double Max) RangeFor(AdjustmentType type) => type switch
    {
        AdjustmentType.PortraitBlur => (0, 100),
        AdjustmentType.BlurCenterX => (0, 100),
        AdjustmentType.BlurCenterY => (0, 100),
        AdjustmentType.NoiseReduction => (0, 100),
        _ => (MinValue, MaxValue)
    };
}
