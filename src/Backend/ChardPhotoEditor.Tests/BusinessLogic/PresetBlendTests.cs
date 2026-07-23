using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// Tests for PresetBlend.ComputeEffectiveAdjustments — the non-destructive preset blend
/// logic that computes render-time adjustment values without ever mutating the manual
/// Adjustments dictionary (per approved change to the preset model).
/// </summary>
public sealed class PresetBlendTests
{
    private static Preset MakePreset(params (AdjustmentType type, double value)[] values) => new()
    {
        PresetId = Guid.NewGuid(),
        Name = "Test",
        IsBuiltIn = true,
        OwnerUserId = null,
        AdjustmentValues = values.ToDictionary(v => v.type, v => v.value),
        CreatedAt = DateTimeOffset.UtcNow
    };

    [Fact]
    public void NoPreset_ReturnsManualAdjustmentsUnchanged()
    {
        var manual = EditState.DefaultAdjustments();
        var result = PresetBlend.ComputeEffectiveAdjustments(manual, null, 100);
        Assert.Same(manual, result);
    }

    [Fact]
    public void ZeroIntensity_ReturnsManualAdjustmentsUnchanged()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 25 };
        var preset = MakePreset((AdjustmentType.Exposure, 80));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 0);

        Assert.Equal(25, result[AdjustmentType.Exposure]); // manual value, preset has zero effect
    }

    [Fact]
    public void FullIntensity_EffectiveValueEqualsPresetValue()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 25 };
        var preset = MakePreset((AdjustmentType.Exposure, 80));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 100);

        Assert.Equal(80, result[AdjustmentType.Exposure]);
    }

    [Fact]
    public void HalfIntensity_EffectiveValueIsMidpoint()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 0 };
        var preset = MakePreset((AdjustmentType.Exposure, 80));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 50);

        Assert.Equal(40, result[AdjustmentType.Exposure]);
    }

    [Fact]
    public void UndefinedAdjustmentType_StaysAtManualValueRegardlessOfIntensity()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Contrast] = 33 };
        var preset = MakePreset((AdjustmentType.Exposure, 80)); // preset doesn't define Contrast

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 100);

        Assert.Equal(33, result[AdjustmentType.Contrast]); // untouched, preset doesn't define it
    }

    [Fact]
    public void OriginalManualAdjustments_AreNeverMutated()
    {
        // Critical invariant: the input dictionary reference/contents must never change.
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 25 };
        var manualSnapshot = new Dictionary<AdjustmentType, double>(manual);
        var preset = MakePreset((AdjustmentType.Exposure, 80));

        PresetBlend.ComputeEffectiveAdjustments(manual, preset, 100);

        Assert.Equal(manualSnapshot, manual); // original untouched
    }

    // --- Property-based tests ---

    [Property]
    public Property EffectiveValue_AlwaysBetweenManualAndPresetValue()
    {
        return Prop.ForAll(
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            Arb.From(Gen.Choose(0, 100).Select(v => (double)v)),
            (manualValue, presetValue, intensity) =>
            {
                var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments())
                {
                    [AdjustmentType.Exposure] = manualValue
                };
                var preset = MakePreset((AdjustmentType.Exposure, presetValue));

                var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, intensity)[AdjustmentType.Exposure];

                var lo = Math.Min(manualValue, presetValue);
                var hi = Math.Max(manualValue, presetValue);
                return result >= lo - 0.0001 && result <= hi + 0.0001;
            });
    }

    [Property]
    public Property ZeroIntensity_AlwaysEqualsManualValue_ForAnyPreset()
    {
        return Prop.ForAll(
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            (manualValue, presetValue) =>
            {
                var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments())
                {
                    [AdjustmentType.Contrast] = manualValue
                };
                var preset = MakePreset((AdjustmentType.Contrast, presetValue));

                var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 0)[AdjustmentType.Contrast];
                return Math.Abs(result - manualValue) < 0.0001;
            });
    }
}
