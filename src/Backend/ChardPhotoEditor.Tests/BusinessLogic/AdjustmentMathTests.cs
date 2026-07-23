using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// Example-based and property-based tests for AdjustmentMath.Clamp (BR1.2).
/// PBT-01: Clamping invariant — output always in [-100, 100]; identity within range.
/// </summary>
public sealed class AdjustmentMathTests
{
    // --- Example-based tests ---

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 50)]
    [InlineData(-50, -50)]
    [InlineData(100, 100)]
    [InlineData(-100, -100)]
    [InlineData(150, 100)]
    [InlineData(-150, -100)]
    [InlineData(double.MaxValue, 100)]
    [InlineData(double.MinValue, -100)]
    public void Clamp_ExampleValues_ReturnsExpected(double input, double expected)
    {
        Assert.Equal(expected, AdjustmentMath.Clamp(input));
    }

    // --- Property-based tests (PBT-01: clamping invariant) ---

    [Property]
    public Property Clamp_OutputAlwaysWithinRange(double value)
    {
        var result = AdjustmentMath.Clamp(value);
        return (result >= AdjustmentMath.MinValue && result <= AdjustmentMath.MaxValue)
            .ToProperty()
            .When(!double.IsNaN(value));
    }

    // --- Scope expansion: PortraitBlur uses [0, 100] instead of [-100, 100] (BR12.2) ---

    [Theory]
    [InlineData(-50, 0)]
    [InlineData(0, 0)]
    [InlineData(50, 50)]
    [InlineData(100, 100)]
    [InlineData(150, 100)]
    public void Clamp_PortraitBlur_UsesZeroToHundredRange(double input, double expected)
    {
        Assert.Equal(expected, AdjustmentMath.Clamp(AdjustmentType.PortraitBlur, input));
    }

    [Theory]
    [InlineData(AdjustmentType.FilmGrain)]
    [InlineData(AdjustmentType.Clarity)]
    [InlineData(AdjustmentType.Texture)]
    [InlineData(AdjustmentType.Dehaze)]
    public void Clamp_NewStandardAdjustments_UseStandardRange(AdjustmentType type)
    {
        Assert.Equal(100, AdjustmentMath.Clamp(type, 500));
        Assert.Equal(-100, AdjustmentMath.Clamp(type, -500));
    }

    [Property]
    public Property Clamp_PortraitBlur_OutputAlwaysWithinZeroToHundred(double value)
    {
        var result = AdjustmentMath.Clamp(AdjustmentType.PortraitBlur, value);
        return (result >= AdjustmentMath.PortraitBlurMinValue && result <= AdjustmentMath.PortraitBlurMaxValue)
            .ToProperty()
            .When(!double.IsNaN(value));
    }

    [Property]
    public Property Clamp_IsIdentityWithinRange(double value)
    {
        // If value is already within range, clamp returns it unchanged.
        var inRange = value >= AdjustmentMath.MinValue && value <= AdjustmentMath.MaxValue;
        var result = AdjustmentMath.Clamp(value);
        return (inRange ? result == value : true)
            .ToProperty()
            .When(!double.IsNaN(value));
    }

    [Property]
    public Property Clamp_IsIdempotent(double value)
    {
        // PBT-01: reset idempotence — clamping twice equals clamping once.
        var once = AdjustmentMath.Clamp(value);
        var twice = AdjustmentMath.Clamp(once);
        return (once == twice)
            .ToProperty()
            .When(!double.IsNaN(value));
    }
}
