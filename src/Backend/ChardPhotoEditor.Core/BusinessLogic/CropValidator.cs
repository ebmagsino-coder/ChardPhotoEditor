using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

public static class CropValidator
{
    public const int MinDimension = 10;

    /// <summary>
    /// Validates a crop region against the (rotated/flipped) image bounds per BR3.1-BR3.3.
    /// Returns null if valid, or an error message describing the first violation found.
    /// </summary>
    public static string? Validate(CropRegion region, int imageWidth, int imageHeight)
    {
        if (region.X < 0 || region.Y < 0)
            return "Crop region must not start outside the image bounds.";

        if (region.Width < MinDimension || region.Height < MinDimension)
            return $"Crop region must be at least {MinDimension}x{MinDimension} pixels.";

        if (region.X + region.Width > imageWidth || region.Y + region.Height > imageHeight)
            return "Crop region must be fully within the image bounds.";

        if (region.AspectRatioLock is not AspectRatioLock.FreeForm and not AspectRatioLock.Original)
        {
            var targetRatio = TargetRatioFor(region.AspectRatioLock);
            var actualRatio = (double)region.Width / region.Height;

            // BR3.3: exact match required (0% tolerance) when a ratio lock other than
            // FreeForm/Original is active.
            if (Math.Abs(actualRatio - targetRatio) > double.Epsilon * 4)
                return $"Crop region must exactly match the {region.AspectRatioLock} aspect ratio.";
        }

        return null;
    }

    public static bool IsValid(CropRegion region, int imageWidth, int imageHeight) =>
        Validate(region, imageWidth, imageHeight) is null;

    private static double TargetRatioFor(AspectRatioLock lockType) => lockType switch
    {
        AspectRatioLock.Square => 1.0,
        AspectRatioLock.FourThree => 4.0 / 3.0,
        AspectRatioLock.SixteenNine => 16.0 / 9.0,
        _ => throw new ArgumentOutOfRangeException(nameof(lockType), lockType, "No fixed target ratio for this lock type.")
    };
}
