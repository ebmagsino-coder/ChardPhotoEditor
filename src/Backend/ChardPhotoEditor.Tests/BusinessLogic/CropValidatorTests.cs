using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// Example-based and property-based tests for CropValidator (BR3.1-BR3.3).
/// PBT-01: Crop validation invariant — accepted regions satisfy all rules; rejected regions violate at least one.
/// </summary>
public sealed class CropValidatorTests
{
    private const int ImageWidth = 1000;
    private const int ImageHeight = 800;

    // --- Example-based tests ---

    [Fact]
    public void ValidRegion_FreeForm_ReturnsNull()
    {
        var region = new CropRegion { X = 10, Y = 10, Width = 200, Height = 150, AspectRatioLock = AspectRatioLock.FreeForm };
        Assert.Null(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void RegionOutsideBounds_ReturnsError()
    {
        var region = new CropRegion { X = 900, Y = 700, Width = 200, Height = 200, AspectRatioLock = AspectRatioLock.FreeForm };
        Assert.NotNull(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void RegionTooSmall_ReturnsError()
    {
        var region = new CropRegion { X = 0, Y = 0, Width = 5, Height = 5, AspectRatioLock = AspectRatioLock.FreeForm };
        Assert.NotNull(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void SquareRatioLock_ExactMatch_Valid()
    {
        var region = new CropRegion { X = 0, Y = 0, Width = 100, Height = 100, AspectRatioLock = AspectRatioLock.Square };
        Assert.Null(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void SquareRatioLock_NotSquare_Invalid()
    {
        var region = new CropRegion { X = 0, Y = 0, Width = 100, Height = 50, AspectRatioLock = AspectRatioLock.Square };
        Assert.NotNull(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void FourThreeRatioLock_ExactMatch_Valid()
    {
        var region = new CropRegion { X = 0, Y = 0, Width = 400, Height = 300, AspectRatioLock = AspectRatioLock.FourThree };
        Assert.Null(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    [Fact]
    public void NegativeCoordinates_Invalid()
    {
        var region = new CropRegion { X = -1, Y = 0, Width = 100, Height = 100, AspectRatioLock = AspectRatioLock.FreeForm };
        Assert.NotNull(CropValidator.Validate(region, ImageWidth, ImageHeight));
    }

    // --- Property-based tests (PBT-01: crop validation invariant) ---

    [Property]
    public Property ValidRegion_AlwaysSatisfiesAllRules()
    {
        // Generate crop regions that should always be valid (FreeForm, within bounds, >= 10x10)
        return Prop.ForAll(
            ValidCropRegionArb(ImageWidth, ImageHeight),
            region => CropValidator.IsValid(region, ImageWidth, ImageHeight));
    }

    [Property]
    public Property InvalidRegion_OutOfBounds_AlwaysRejected()
    {
        // Any region exceeding image bounds is always rejected
        return Prop.ForAll(
            Arb.From(
                from x in Gen.Choose(0, ImageWidth)
                from y in Gen.Choose(0, ImageHeight)
                from w in Gen.Choose(CropValidator.MinDimension, ImageWidth * 2)
                from h in Gen.Choose(CropValidator.MinDimension, ImageHeight * 2)
                where (x + w > ImageWidth || y + h > ImageHeight)
                select new CropRegion { X = x, Y = y, Width = w, Height = h, AspectRatioLock = AspectRatioLock.FreeForm }),
            region => !CropValidator.IsValid(region, ImageWidth, ImageHeight));
    }

    // --- Custom generators (PBT-07) ---

    private static Arbitrary<CropRegion> ValidCropRegionArb(int imgW, int imgH)
    {
        var gen =
            from w in Gen.Choose(CropValidator.MinDimension, imgW)
            from h in Gen.Choose(CropValidator.MinDimension, imgH)
            from x in Gen.Choose(0, imgW - w)
            from y in Gen.Choose(0, imgH - h)
            select new CropRegion { X = x, Y = y, Width = w, Height = h, AspectRatioLock = AspectRatioLock.FreeForm };
        return Arb.From(gen);
    }
}
