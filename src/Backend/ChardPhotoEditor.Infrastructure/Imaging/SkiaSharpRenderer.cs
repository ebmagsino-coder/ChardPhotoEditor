using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using ChardPhotoEditor.Infrastructure.Segmentation;
using SkiaSharp;

namespace ChardPhotoEditor.Infrastructure.Imaging;

/// <summary>
/// Server-side image rendering using SkiaSharp. Applies the fixed pipeline order
/// per BR2.1/BR13.4: (1) Rotate/Flip, (2) Segmentation+Blur (if PortraitBlur > 0),
/// (3) Crop, (4) Color/tone adjustments.
/// Deterministic output for the same inputs (BR11.2), except when PortraitBlur segmentation
/// is involved — segmentation model inference is deterministic for a fixed model/input,
/// but is documented as a partial exception since ML models are the one non-pure-math
/// component in the pipeline.
/// </summary>
public sealed class SkiaSharpRenderer : IImageRenderer
{
    private const int ThumbnailMaxDimension = 400;
    private const int MaxAllowedDimension = 8000; // BR8.3
    private const float MaxBlurSigma = 25f; // Maximum Gaussian blur sigma at PortraitBlur=100

    private readonly ISegmentationModel? _segmentationModel;

    public SkiaSharpRenderer(ISegmentationModel? segmentationModel = null)
    {
        _segmentationModel = segmentationModel;
    }

    public Task<byte[]> RenderFinalAsync(byte[] originalImageData, EditState editState, RenderOptions options, CancellationToken ct = default)
    {
        using var bitmap = SKBitmap.Decode(originalImageData)
            ?? throw new InvalidOperationException("Unable to decode original image for rendering.");

        var rotated = ApplyRotationAndFlip(bitmap, editState.Rotation, editState.FlipHorizontal, editState.FlipVertical);
        var blurStrength = editState.Adjustments.GetValueOrDefault(AdjustmentType.PortraitBlur, 0);
        var blurred = blurStrength > 0 ? ApplyPortraitBlur(rotated, blurStrength) : rotated;
        var cropped = ApplyCrop(blurred, editState.Crop);
        var adjusted = ApplyAdjustments(cropped, editState.Adjustments);

        try
        {
            return Task.FromResult(Encode(adjusted, options));
        }
        finally
        {
            // Pipeline stages may return their input when no work is required. Dispose each
            // owned intermediate exactly once and let the using declaration dispose bitmap.
            var disposed = new HashSet<SKBitmap>(ReferenceEqualityComparer.Instance);
            foreach (var intermediate in new[] { adjusted, cropped, blurred, rotated })
            {
                if (!ReferenceEquals(intermediate, bitmap) && disposed.Add(intermediate))
                    intermediate.Dispose();
            }
        }
    }

    /// <summary>
    /// Applies ML-based background blur (BR13.1-BR13.3). If segmentation is unavailable
    /// or fails, returns the source unchanged (fail-safe default, BR13.3) — never throws.
    /// </summary>
    private SKBitmap ApplyPortraitBlur(SKBitmap source, double blurStrength)
    {
        if (_segmentationModel is null || !_segmentationModel.IsAvailable)
            return source; // BR13.3: model unavailable -> no blur, render proceeds normally

        var rgba = BitmapToRgbaBytes(source);
        var mask = _segmentationModel.TrySegment(rgba, source.Width, source.Height);
        if (mask is null)
            return source; // BR13.3: segmentation failed -> no blur, fail-safe default

        var sigma = (float)(blurStrength / ChardPhotoEditor.Core.BusinessLogic.AdjustmentMath.PortraitBlurMaxValue * MaxBlurSigma);

        using var fullyBlurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(fullyBlurred))
        using (var blurPaint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(sigma, sigma) })
        {
            canvas.DrawBitmap(source, 0, 0, blurPaint);
        }

        // Composite: foreground (mask ~1.0) keeps original pixels, background (mask ~0.0) uses blurred pixels.
        var result = new SKBitmap(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                var foregroundProbability = mask[y, x];
                var sharp = source.GetPixel(x, y);
                var blur = fullyBlurred.GetPixel(x, y);
                var blended = LerpColor(blur, sharp, foregroundProbability);
                result.SetPixel(x, y, blended);
            }
        }

        return result;
    }

    private static SKColor LerpColor(SKColor from, SKColor to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new SKColor(
            (byte)(from.Red + (to.Red - from.Red) * t),
            (byte)(from.Green + (to.Green - from.Green) * t),
            (byte)(from.Blue + (to.Blue - from.Blue) * t),
            (byte)(from.Alpha + (to.Alpha - from.Alpha) * t));
    }

    private static byte[] BitmapToRgbaBytes(SKBitmap bitmap)
    {
        var info = new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        var buffer = new byte[bitmap.Width * bitmap.Height * 4];
        using var target = new SKBitmap(info);
        bitmap.ScalePixels(target, new SKSamplingOptions());
        System.Runtime.InteropServices.Marshal.Copy(target.GetPixels(), buffer, 0, buffer.Length);
        return buffer;
    }

    public Task<byte[]> GenerateThumbnailAsync(byte[] originalImageData, string originalContentType, CancellationToken ct = default)
    {
        using var bitmap = SKBitmap.Decode(originalImageData)
            ?? throw new InvalidOperationException("Unable to decode image for thumbnail generation.");

        // BR8.3: validate max dimension
        if (bitmap.Width > MaxAllowedDimension || bitmap.Height > MaxAllowedDimension)
            throw new InvalidOperationException($"Image dimensions ({bitmap.Width}x{bitmap.Height}) exceed maximum allowed ({MaxAllowedDimension}x{MaxAllowedDimension}).");

        // Resize to thumbnail
        var scale = Math.Min((float)ThumbnailMaxDimension / bitmap.Width, (float)ThumbnailMaxDimension / bitmap.Height);
        scale = Math.Min(scale, 1f); // never upscale
        var thumbWidth = (int)(bitmap.Width * scale);
        var thumbHeight = (int)(bitmap.Height * scale);

        using var resized = bitmap.Resize(new SKImageInfo(thumbWidth, thumbHeight), SKSamplingOptions.Default);
        using var image = SKImage.FromBitmap(resized ?? bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 80);
        return Task.FromResult(data.ToArray());
    }

    public Task<(int Width, int Height)> GetImageDimensionsAsync(byte[] imageData, CancellationToken ct = default)
    {
        using var bitmap = SKBitmap.Decode(imageData);
        if (bitmap is null) return Task.FromResult((0, 0));
        return Task.FromResult((bitmap.Width, bitmap.Height));
    }

    private static SKBitmap ApplyRotationAndFlip(SKBitmap source, double rotation, bool flipH, bool flipV)
    {
        if (rotation == 0 && !flipH && !flipV)
            return source;

        var rotRadians = (float)(rotation * Math.PI / 180.0);
        var cos = Math.Abs(Math.Cos(rotRadians));
        var sin = Math.Abs(Math.Sin(rotRadians));
        var newWidth = (int)(source.Width * cos + source.Height * sin);
        var newHeight = (int)(source.Width * sin + source.Height * cos);

        var result = new SKBitmap(newWidth, newHeight);
        using var canvas = new SKCanvas(result);
        canvas.Translate(newWidth / 2f, newHeight / 2f);
        canvas.RotateDegrees((float)rotation);
        if (flipH) canvas.Scale(-1, 1);
        if (flipV) canvas.Scale(1, -1);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0, new SKPaint());
        return result;
    }

    private static SKBitmap ApplyCrop(SKBitmap source, CropRegion? crop)
    {
        if (crop is null)
            return source;

        // Clamp crop to actual source bounds to prevent out-of-bounds or blank results.
        var x = Math.Max(0, Math.Min(crop.X, source.Width - 1));
        var y = Math.Max(0, Math.Min(crop.Y, source.Height - 1));
        var w = Math.Max(1, Math.Min(crop.Width, source.Width - x));
        var h = Math.Max(1, Math.Min(crop.Height, source.Height - y));

        var rect = new SKRectI(x, y, x + w, y + h);
        var subset = new SKBitmap();
        if (source.ExtractSubset(subset, rect))
            return subset;

        // Fallback: return source uncropped if extraction fails
        return source;
    }

    private static SKBitmap ApplyAdjustments(SKBitmap source, IReadOnlyDictionary<AdjustmentType, double> adjustments)
    {
        // Keep the operation order identical to canvasRenderer.ts so a preset has the
        // same direction and closely bounded appearance in preview and final export.
        var current = ApplyColorAdjustments(source, adjustments);

        var clarity = adjustments.GetValueOrDefault(AdjustmentType.Clarity);
        var texture = adjustments.GetValueOrDefault(AdjustmentType.Texture);
        if (clarity != 0 || texture != 0)
            current = ReplaceOwned(current, ApplyUnsharpMask(current, (clarity + texture) / 200.0, 4));

        var sharpening = adjustments.GetValueOrDefault(AdjustmentType.Sharpening);
        if (sharpening != 0)
            current = ReplaceOwned(current, ApplyUnsharpMask(current, sharpening / 100.0, 1));

        var vignette = adjustments.GetValueOrDefault(AdjustmentType.Vignette);
        if (vignette != 0)
            current = ReplaceOwned(current, ApplyVignette(current, vignette));

        var grain = adjustments.GetValueOrDefault(AdjustmentType.FilmGrain);
        if (grain != 0)
            current = ReplaceOwned(current, ApplyFilmGrain(current, grain));

        return current;
    }

    private static SKBitmap ReplaceOwned(SKBitmap previous, SKBitmap next)
    {
        if (!ReferenceEquals(previous, next))
            previous.Dispose();
        return next;
    }

    /// <summary>
    /// Per-pixel implementation of the browser's flat color/tone pass. Processing in
    /// normalized channel space avoids Skia color-matrix composition differences and
    /// supports luminance-gated Highlights/Shadows plus Tint.
    /// </summary>
    private static SKBitmap ApplyColorAdjustments(
        SKBitmap source,
        IReadOnlyDictionary<AdjustmentType, double> adjustments)
    {
        // A true identity path avoids floating-point round-off when a photo has no
        // flat color/tone edits (for example, 10 becoming 9 after normalization).
        if (adjustments.GetValueOrDefault(AdjustmentType.Brightness) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Contrast) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Exposure) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Saturation) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Temperature) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Tint) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Dehaze) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Highlights) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Shadows) == 0)
        {
            return source.Copy();
        }

        var brightness = adjustments.GetValueOrDefault(AdjustmentType.Brightness) / 100.0 * 0.5;
        var contrast = 1.0 + adjustments.GetValueOrDefault(AdjustmentType.Contrast) / 100.0;
        var exposure = Math.Pow(2, adjustments.GetValueOrDefault(AdjustmentType.Exposure) / 100.0);
        var saturation = 1.0 + adjustments.GetValueOrDefault(AdjustmentType.Saturation) / 100.0;
        var temperature = adjustments.GetValueOrDefault(AdjustmentType.Temperature) / 100.0 * 0.3;
        var tint = adjustments.GetValueOrDefault(AdjustmentType.Tint) / 100.0 * 0.3;
        var dehazeContrast = 1.0 + adjustments.GetValueOrDefault(AdjustmentType.Dehaze) / 100.0 * 0.4;
        var highlights = adjustments.GetValueOrDefault(AdjustmentType.Highlights) / 100.0;
        var shadows = adjustments.GetValueOrDefault(AdjustmentType.Shadows) / 100.0;

        const double rWeight = 0.3086;
        const double gWeight = 0.6094;
        const double bWeight = 0.0820;

        var result = new SKBitmap(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var pixel = source.GetPixel(x, y);
                var r = pixel.Red / 255.0;
                var g = pixel.Green / 255.0;
                var b = pixel.Blue / 255.0;

                r *= exposure; g *= exposure; b *= exposure;
                r = (r - 0.5) * contrast + 0.5;
                g = (g - 0.5) * contrast + 0.5;
                b = (b - 0.5) * contrast + 0.5;
                r = (r - 0.5) * dehazeContrast + 0.5;
                g = (g - 0.5) * dehazeContrast + 0.5;
                b = (b - 0.5) * dehazeContrast + 0.5;
                r += brightness; g += brightness; b += brightness;

                var luma = rWeight * r + gWeight * g + bWeight * b;
                if (highlights != 0)
                {
                    var weight = Math.Max(0, luma - 0.5) * 2;
                    var delta = highlights * weight * 0.4;
                    r += delta; g += delta; b += delta;
                }
                if (shadows != 0)
                {
                    var weight = Math.Max(0, 0.5 - luma) * 2;
                    var delta = shadows * weight * 0.4;
                    r += delta; g += delta; b += delta;
                }

                var gray = rWeight * r + gWeight * g + bWeight * b;
                r = gray + saturation * (r - gray);
                g = gray + saturation * (g - gray);
                b = gray + saturation * (b - gray);

                r += temperature;
                b -= temperature;
                r += tint * 0.5;
                g -= tint;
                b += tint * 0.5;

                result.SetPixel(x, y, new SKColor(
                    ClampByte(r * 255),
                    ClampByte(g * 255),
                    ClampByte(b * 255),
                    pixel.Alpha));
            }
        }

        return result;
    }

    private static SKBitmap ApplyUnsharpMask(SKBitmap source, double strength, int radius)
    {
        using var blurred = BoxBlur(source, radius);
        var result = new SKBitmap(source.Width, source.Height);

        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var original = source.GetPixel(x, y);
                var blur = blurred.GetPixel(x, y);
                result.SetPixel(x, y, new SKColor(
                    ClampByte(original.Red + (original.Red - blur.Red) * strength),
                    ClampByte(original.Green + (original.Green - blur.Green) * strength),
                    ClampByte(original.Blue + (original.Blue - blur.Blue) * strength),
                    original.Alpha));
            }
        }

        return result;
    }

    private static SKBitmap BoxBlur(SKBitmap source, int radius)
    {
        var result = new SKBitmap(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                long red = 0, green = 0, blue = 0;
                var count = 0;
                for (var dy = -radius; dy <= radius; dy++)
                {
                    var sampleY = y + dy;
                    if (sampleY < 0 || sampleY >= source.Height) continue;
                    for (var dx = -radius; dx <= radius; dx++)
                    {
                        var sampleX = x + dx;
                        if (sampleX < 0 || sampleX >= source.Width) continue;
                        var sample = source.GetPixel(sampleX, sampleY);
                        red += sample.Red;
                        green += sample.Green;
                        blue += sample.Blue;
                        count++;
                    }
                }

                var alpha = source.GetPixel(x, y).Alpha;
                result.SetPixel(x, y, new SKColor(
                    (byte)(red / count),
                    (byte)(green / count),
                    (byte)(blue / count),
                    alpha));
            }
        }

        return result;
    }

    private static SKBitmap ApplyVignette(SKBitmap source, double vignetteAmount)
    {
        var result = new SKBitmap(source.Width, source.Height);
        var centerX = source.Width / 2.0;
        var centerY = source.Height / 2.0;
        var maxDistance = Math.Sqrt(centerX * centerX + centerY * centerY);
        var strength = vignetteAmount / 100.0;

        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var pixel = source.GetPixel(x, y);
                var dx = x - centerX;
                var dy = y - centerY;
                var distance = Math.Sqrt(dx * dx + dy * dy) / maxDistance;
                var factor = 1.0 - strength * distance * distance * 0.7;
                result.SetPixel(x, y, new SKColor(
                    ClampByte(pixel.Red * factor),
                    ClampByte(pixel.Green * factor),
                    ClampByte(pixel.Blue * factor),
                    pixel.Alpha));
            }
        }

        return result;
    }

    /// <summary>
    /// Applies deterministic film grain. Browser and server use the same amplitude and
    /// dimension-derived seed, but different platform PRNGs, so parity is visual rather
    /// than pixel-identical for grain-only output.
    /// </summary>
    private static SKBitmap ApplyFilmGrain(SKBitmap source, double grainAmount)
    {
        var intensity = Math.Abs(grainAmount) / 100.0 * 40.0;
        var rng = new Random(source.Width * 397 + source.Height);
        var result = new SKBitmap(source.Width, source.Height);

        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var pixel = source.GetPixel(x, y);
                var noise = (rng.NextDouble() * 2 - 1) * intensity;
                result.SetPixel(x, y, new SKColor(
                    ClampByte(pixel.Red + noise),
                    ClampByte(pixel.Green + noise),
                    ClampByte(pixel.Blue + noise),
                    pixel.Alpha));
            }
        }

        return result;
    }

    private static byte ClampByte(double value) => (byte)Math.Clamp(value, 0, 255);

    private static byte[] Encode(SKBitmap bitmap, RenderOptions options)
    {
        var format = options.Format switch
        {
            ExportFormat.Jpeg => SKEncodedImageFormat.Jpeg,
            ExportFormat.Png => SKEncodedImageFormat.Png,
            ExportFormat.WebP => SKEncodedImageFormat.Webp,
            _ => SKEncodedImageFormat.Jpeg
        };

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, options.Quality);
        return data.ToArray();
    }
}
