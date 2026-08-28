using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Computes the "effective" adjustment values used for rendering (preview + export).
///
/// Model: a preset behaves like a separate layer stacked on top of the user's manual
/// sliders, the way a filter does in the iPhone Photos app. The preset's contribution is
/// scaled by intensity/100 and ADDED to the manual value, then clamped to the type's range.
///
///     effective = clamp(manual + presetValue * intensity/100)
///
/// Consequences:
///  - Manual Adjustments are never mutated (presets remain non-destructive).
///  - A slider always responds, even while a preset is applied — it offsets the preset
///    rather than being overridden by it.
///  - The intensity slider keeps scaling the preset's contribution at any manual value.
///  - Intensity 0 always collapses to exactly the manual value.
///
/// Positional adjustments (blur focus point) are interpolated rather than summed, since
/// adding two coordinates is meaningless.
/// </summary>
public static class PresetBlend
{
    public static IReadOnlyDictionary<AdjustmentType, double> ComputeEffectiveAdjustments(
        IReadOnlyDictionary<AdjustmentType, double> manualAdjustments,
        Preset? appliedPreset,
        double presetIntensity)
    {
        if (appliedPreset is null || presetIntensity <= 0)
            return manualAdjustments;

        var t = Math.Clamp(presetIntensity, 0.0, 100.0) / 100.0;
        var effective = new Dictionary<AdjustmentType, double>(manualAdjustments);

        foreach (var (type, presetValue) in appliedPreset.AdjustmentValues)
        {
            var manualValue = manualAdjustments.GetValueOrDefault(type, 0.0);

            var blended = IsPositional(type)
                ? Lerp(manualValue, presetValue, t)   // coordinates interpolate
                : manualValue + presetValue * t;      // effects stack

            effective[type] = AdjustmentMath.Clamp(type, blended);
        }

        return effective;
    }

    /// <summary>
    /// Positional adjustments describe a location in the image, not an effect strength,
    /// so they must be interpolated instead of summed.
    /// </summary>
    private static bool IsPositional(AdjustmentType type) =>
        type is AdjustmentType.BlurCenterX or AdjustmentType.BlurCenterY;

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;
}
