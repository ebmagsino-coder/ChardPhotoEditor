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
        var blurred = blurStrength > 0 ? ApplyPortraitBlur(rotated, blurStrength, editState.Adjustments) : rotated;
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
    /// Applies a center-focus depth-of-field blur. Uses a radial gradient mask where
    /// the center of the image stays sharp and edges get progressively blurred —
    /// simulates a shallow depth-of-field portrait effect without requiring ML inference.
    /// Falls back to this heuristic when no ONNX segmentation model is available.
    /// </summary>
    private SKBitmap ApplyPortraitBlur(SKBitmap source, double blurStrength, IReadOnlyDictionary<AdjustmentType, double> adjustments)
    {
        var sigma = (float)(blurStrength / ChardPhotoEditor.Core.BusinessLogic.AdjustmentMath.PortraitBlurMaxValue * MaxBlurSigma);

        // If ML model is available and working, use it for precise subject masking
        if (_segmentationModel is not null && _segmentationModel.IsAvailable)
        {
            var rgba = BitmapToRgbaBytes(source);
            var mask = _segmentationModel.TrySegment(rgba, source.Width, source.Height);
            if (mask is not null)
            {
                return ApplyMaskedBlur(source, mask, sigma);
            }
        }

        // Heuristic fallback: center-focus radial blur (no ML needed)
        var centerXPct = adjustments.GetValueOrDefault(AdjustmentType.BlurCenterX, 50) / 100.0;
        var centerYPct = adjustments.GetValueOrDefault(AdjustmentType.BlurCenterY, 50) / 100.0;
        return ApplyRadialDepthBlur(source, sigma, centerXPct, centerYPct);
    }

    private static SKBitmap ApplyRadialDepthBlur(SKBitmap source, float sigma, double centerXPct, double centerYPct)
    {
        using var fullyBlurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(fullyBlurred))
        using (var blurPaint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(sigma, sigma) })
        {
            canvas.DrawBitmap(source, 0, 0, blurPaint);
        }

        var cx = source.Width * centerXPct;
        var cy = source.Height * centerYPct;
        var maxDist = Math.Sqrt(Math.Max(cx, source.Width - cx) * Math.Max(cx, source.Width - cx)
                              + Math.Max(cy, source.Height - cy) * Math.Max(cy, source.Height - cy));

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        using var blurBgra = fullyBlurred.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var blurSpan = blurBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();

        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var y = 0; y < source.Height; y++)
            {
                var dy = y - cy;
                for (var x = 0; x < source.Width; x++)
                {
                    var dx = x - cx;
                    var dist = Math.Sqrt(dx * dx + dy * dy) / maxDist;
                    // Ramp: 0 blur at center, full blur beyond 40% radius
                    var blurAmount = Math.Clamp((dist - 0.25) / 0.35, 0.0, 1.0);

                    var i = (y * source.Width + x) * 4;
                    dst[i + 0] = (byte)(srcSpan[i + 0] + (blurSpan[i + 0] - srcSpan[i + 0]) * blurAmount);
                    dst[i + 1] = (byte)(srcSpan[i + 1] + (blurSpan[i + 1] - srcSpan[i + 1]) * blurAmount);
                    dst[i + 2] = (byte)(srcSpan[i + 2] + (blurSpan[i + 2] - srcSpan[i + 2]) * blurAmount);
                    dst[i + 3] = srcSpan[i + 3];
                }
            }
        }

        return result;
    }

    private static SKBitmap ApplyMaskedBlur(SKBitmap source, float[,] mask, float sigma)
    {
        using var fullyBlurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(fullyBlurred))
        using (var blurPaint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(sigma, sigma) })
        {
            canvas.DrawBitmap(source, 0, 0, blurPaint);
        }

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        using var blurBgra = fullyBlurred.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var blurSpan = blurBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();

        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var y = 0; y < source.Height; y++)
            {
                for (var x = 0; x < source.Width; x++)
                {
                    var fg = Math.Clamp(mask[y, x], 0f, 1f);
                    var i = (y * source.Width + x) * 4;
                    dst[i + 0] = (byte)(blurSpan[i + 0] + (srcSpan[i + 0] - blurSpan[i + 0]) * fg);
                    dst[i + 1] = (byte)(blurSpan[i + 1] + (srcSpan[i + 1] - blurSpan[i + 1]) * fg);
                    dst[i + 2] = (byte)(blurSpan[i + 2] + (srcSpan[i + 2] - blurSpan[i + 2]) * fg);
                    dst[i + 3] = srcSpan[i + 3];
                }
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

        // Definition: wider radius than Sharpening so it builds local contrast/depth
        // without amplifying pixel-level noise (per Apple's description).
        var definition = adjustments.GetValueOrDefault(AdjustmentType.Definition);
        if (definition != 0)
            current = ReplaceOwned(current, ApplyUnsharpMask(current, definition / 100.0, 3));

        var noiseReduction = adjustments.GetValueOrDefault(AdjustmentType.NoiseReduction);
        if (noiseReduction > 0)
            current = ReplaceOwned(current, ApplyNoiseReduction(current, noiseReduction / 100.0));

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
    /// High-performance color/tone pass using direct pixel-buffer access.
    /// Implements the same math as the browser canvasRenderer for parity, including
    /// luminance-gated Highlights/Shadows and Tint.
    /// </summary>
    private static SKBitmap ApplyColorAdjustments(
        SKBitmap source,
        IReadOnlyDictionary<AdjustmentType, double> adjustments)
    {
        if (adjustments.GetValueOrDefault(AdjustmentType.Brightness) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Contrast) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Exposure) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Saturation) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Temperature) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Tint) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Dehaze) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Highlights) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Shadows) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.BlackPoint) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Brilliance) == 0
            && adjustments.GetValueOrDefault(AdjustmentType.Vibrance) == 0)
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
        var brilliance = adjustments.GetValueOrDefault(AdjustmentType.Brilliance) / 100.0;
        var vibrance = adjustments.GetValueOrDefault(AdjustmentType.Vibrance) / 100.0;
        // Black Point as a levels operation (iPhone: increase => deeper blacks).
        var bp = adjustments.GetValueOrDefault(AdjustmentType.BlackPoint) / 100.0;
        var bpCrushLevel = bp > 0 ? bp * 0.3 : 0.0;
        var bpCrushScale = bp > 0 ? 1.0 / (1.0 - bpCrushLevel) : 1.0;
        var bpLift = bp < 0 ? -bp * 0.25 : 0.0;

        const double rWeight = 0.3086;
        const double gWeight = 0.6094;
        const double bWeight = 0.0820;

        // Ensure BGRA8888 for direct pixel access
        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcCopy = source.Copy(SKColorType.Bgra8888);
        var srcSpan = srcCopy.GetPixelSpan();
        var dstPtr = result.GetPixels();
        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, result.Width * result.Height * 4);
            for (var i = 0; i < srcSpan.Length; i += 4)
            {
                var r = srcSpan[i + 2] / 255.0;
                var g = srcSpan[i + 1] / 255.0;
                var b = srcSpan[i + 0] / 255.0;
                var a = srcSpan[i + 3];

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
                    var t = Math.Max(0, luma - 0.5) * 2;
                    var weight = t * t;
                    var delta = highlights * weight;
                    r += delta; g += delta; b += delta;
                }
                if (shadows != 0)
                {
                    var t = Math.Max(0, 0.5 - luma) * 2;
                    var weight = t * t;
                    var delta = shadows * weight;
                    r += delta; g += delta; b += delta;
                }

                var gray = rWeight * r + gWeight * g + bWeight * b;
                r = gray + saturation * (r - gray);
                g = gray + saturation * (g - gray);
                b = gray + saturation * (b - gray);

                r += temperature; b -= temperature;
                r += tint * 0.5; g -= tint; b += tint * 0.5;

                // Black Point: levels operation. Positive deepens blacks, negative softens them.
                if (bpCrushLevel > 0)
                {
                    r = (r - bpCrushLevel) * bpCrushScale;
                    g = (g - bpCrushLevel) * bpCrushScale;
                    b = (b - bpCrushLevel) * bpCrushScale;
                }
                else if (bpLift > 0)
                {
                    r = bpLift + r * (1 - bpLift);
                    g = bpLift + g * (1 - bpLift);
                    b = bpLift + b * (1 - bpLift);
                }

                // Brilliance: brightens darks, eases highlights, adds contrast — colour neutral
                if (brilliance != 0)
                {
                    var lumaB = rWeight * r + gWeight * g + bWeight * b;
                    var lift = Math.Max(0, 0.5 - lumaB) * brilliance * 0.6;
                    var compress = Math.Max(0, lumaB - 0.5) * brilliance * -0.2;
                    r += lift + compress; g += lift + compress; b += lift + compress;
                }

                // Vibrance: boosts muted colours more; 0.7 ceiling prevents full greyscale at -100
                if (vibrance != 0)
                {
                    var maxC = Math.Max(r, Math.Max(g, b));
                    var minC = Math.Min(r, Math.Min(g, b));
                    var curSat = maxC > 0 ? (maxC - minC) / maxC : 0.0;
                    var multiplier = 1 + vibrance * (1 - curSat) * 0.7;
                    var grayV = rWeight * r + gWeight * g + bWeight * b;
                    r = grayV + multiplier * (r - grayV);
                    g = grayV + multiplier * (g - grayV);
                    b = grayV + multiplier * (b - grayV);
                }

                dst[i + 2] = ClampByte(r * 255);
                dst[i + 1] = ClampByte(g * 255);
                dst[i + 0] = ClampByte(b * 255);
                dst[i + 3] = a;
            }
        }

        return result;
    }

    private static SKBitmap ApplyUnsharpMask(SKBitmap source, double strength, int radius)
    {
        // Use Skia's built-in blur (GPU-friendly) then blend difference manually via spans
        using var blurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(blurred))
        using (var paint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(radius * 2, radius * 2) })
        {
            canvas.DrawBitmap(source, 0, 0, paint);
        }

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        using var blurBgra = blurred.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var blurSpan = blurBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();
        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var i = 0; i < srcSpan.Length; i += 4)
            {
                dst[i + 0] = ClampByte(srcSpan[i + 0] + (srcSpan[i + 0] - blurSpan[i + 0]) * strength);
                dst[i + 1] = ClampByte(srcSpan[i + 1] + (srcSpan[i + 1] - blurSpan[i + 1]) * strength);
                dst[i + 2] = ClampByte(srcSpan[i + 2] + (srcSpan[i + 2] - blurSpan[i + 2]) * strength);
                dst[i + 3] = srcSpan[i + 3];
            }
        }

        return result;
    }

    private static SKBitmap ApplyVignette(SKBitmap source, double vignetteAmount)
    {
        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();
        var centerX = source.Width / 2.0;
        var centerY = source.Height / 2.0;
        var maxDistance = Math.Sqrt(centerX * centerX + centerY * centerY);
        var str = vignetteAmount / 100.0;

        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var y = 0; y < source.Height; y++)
            {
                var dy = y - centerY;
                for (var x = 0; x < source.Width; x++)
                {
                    var dx = x - centerX;
                    var dist = Math.Sqrt(dx * dx + dy * dy) / maxDistance;
                    var factor = 1.0 - str * dist * dist * 0.7;
                    var i = (y * source.Width + x) * 4;
                    dst[i + 0] = ClampByte(srcSpan[i + 0] * factor);
                    dst[i + 1] = ClampByte(srcSpan[i + 1] * factor);
                    dst[i + 2] = ClampByte(srcSpan[i + 2] * factor);
                    dst[i + 3] = srcSpan[i + 3];
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Deterministic film grain using span access. Same amplitude formula as browser.
    /// </summary>
    private static SKBitmap ApplyFilmGrain(SKBitmap source, double grainAmount)
    {
        var intensity = Math.Abs(grainAmount) / 100.0 * 40.0;
        var rng = new Random(source.Width * 397 + source.Height);
        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();

        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var i = 0; i < srcSpan.Length; i += 4)
            {
                var noise = (rng.NextDouble() * 2 - 1) * intensity;
                dst[i + 0] = ClampByte(srcSpan[i + 0] + noise);
                dst[i + 1] = ClampByte(srcSpan[i + 1] + noise);
                dst[i + 2] = ClampByte(srcSpan[i + 2] + noise);
                dst[i + 3] = srcSpan[i + 3];
            }
        }

        return result;
    }

    private static byte ClampByte(double value) => (byte)Math.Clamp(value, 0, 255);

    /// <summary>
    /// Noise reduction via blur-blend. Higher strength = smoother but softer.
    /// </summary>
    private static SKBitmap ApplyNoiseReduction(SKBitmap source, double strength)
    {
        var radius = Math.Max(1, (int)Math.Round(strength * 3));
        using var blurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(blurred))
        using (var paint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(radius, radius) })
        {
            canvas.DrawBitmap(source, 0, 0, paint);
        }

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var result = new SKBitmap(info);
        using var srcBgra = source.Copy(SKColorType.Bgra8888);
        using var blurBgra = blurred.Copy(SKColorType.Bgra8888);
        var srcSpan = srcBgra.GetPixelSpan();
        var blurSpan = blurBgra.GetPixelSpan();
        var dstPtr = result.GetPixels();

        unsafe
        {
            var dst = new Span<byte>((void*)dstPtr, srcSpan.Length);
            for (var i = 0; i < srcSpan.Length; i += 4)
            {
                dst[i + 0] = (byte)(srcSpan[i + 0] + (blurSpan[i + 0] - srcSpan[i + 0]) * strength);
                dst[i + 1] = (byte)(srcSpan[i + 1] + (blurSpan[i + 1] - srcSpan[i + 1]) * strength);
                dst[i + 2] = (byte)(srcSpan[i + 2] + (blurSpan[i + 2] - srcSpan[i + 2]) * strength);
                dst[i + 3] = srcSpan[i + 3];
            }
        }

        return result;
    }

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
