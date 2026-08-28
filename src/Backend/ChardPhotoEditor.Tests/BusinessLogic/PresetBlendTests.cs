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
    public void FullIntensity_StacksPresetOnTopOfManualValue()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 25 };
        var preset = MakePreset((AdjustmentType.Exposure, 40));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 100);

        Assert.Equal(65, result[AdjustmentType.Exposure]); // 25 manual + 40 preset
    }

    [Fact]
    public void Stacking_ClampsToTypeRange()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 80 };
        var preset = MakePreset((AdjustmentType.Exposure, 60));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 100);

        Assert.Equal(100, result[AdjustmentType.Exposure]); // 80 + 60 = 140, clamped
    }

    [Fact]
    public void HalfIntensity_ScalesPresetContribution()
    {
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Exposure] = 0 };
        var preset = MakePreset((AdjustmentType.Exposure, 80));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 50);

        Assert.Equal(40, result[AdjustmentType.Exposure]);
    }

    [Fact]
    public void ManualSliderStillOffsetsPreset_WhilePresetRemainsApplied()
    {
        // Regression guard: a slider must keep responding once a preset is applied.
        var preset = MakePreset((AdjustmentType.Highlights, -22));

        var untouched = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments());
        var nudged = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.Highlights] = 30 };

        var withoutManual = PresetBlend.ComputeEffectiveAdjustments(untouched, preset, 100)[AdjustmentType.Highlights];
        var withManual = PresetBlend.ComputeEffectiveAdjustments(nudged, preset, 100)[AdjustmentType.Highlights];

        Assert.Equal(-22, withoutManual);
        Assert.Equal(8, withManual); // 30 manual + (-22) preset — slider clearly moved the result
        Assert.NotEqual(withoutManual, withManual);
    }

    [Fact]
    public void PositionalAdjustments_InterpolateInsteadOfStacking()
    {
        // Adding two coordinates is meaningless, so focus point must interpolate.
        var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments()) { [AdjustmentType.BlurCenterX] = 50 };
        var preset = MakePreset((AdjustmentType.BlurCenterX, 90));

        var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, 50)[AdjustmentType.BlurCenterX];

        Assert.Equal(70, result); // midpoint of 50 and 90, not 50 + 45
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
    public Property EffectiveValue_AlwaysStaysWithinTypeRange()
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
                var (min, max) = AdjustmentMath.RangeFor(AdjustmentType.Exposure);

                return result >= min - 0.0001 && result <= max + 0.0001;
            });
    }

    [Property]
    public Property EffectiveValue_EqualsClampedSumOfManualAndScaledPreset()
    {
        return Prop.ForAll(
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            Arb.From(Gen.Choose(0, 100).Select(v => (double)v)),
            (manualValue, presetValue, intensity) =>
            {
                var manual = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments())
                {
                    [AdjustmentType.Contrast] = manualValue
                };
                var preset = MakePreset((AdjustmentType.Contrast, presetValue));

                var result = PresetBlend.ComputeEffectiveAdjustments(manual, preset, intensity)[AdjustmentType.Contrast];
                var expected = AdjustmentMath.Clamp(
                    AdjustmentType.Contrast, manualValue + presetValue * (intensity / 100.0));

                return Math.Abs(result - expected) < 0.0001;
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
