using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Computes the "effective" adjustment values used for rendering (preview + export) by
/// blending the user's manual Adjustments with an applied preset's AdjustmentValues at
/// the given intensity — WITHOUT ever mutating the manual Adjustments themselves
/// (per approved change: presets no longer overwrite adjustment sliders).
///
/// For each adjustment type the preset defines, the effective value is a linear
/// interpolation between the manual value and the preset's value, weighted by
/// intensity/100. Adjustment types the preset does not define are left at their
/// manual value regardless of intensity (nothing to blend toward).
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
            effective[type] = Lerp(manualValue, presetValue, t);
        }

        return effective;
    }

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;
}
