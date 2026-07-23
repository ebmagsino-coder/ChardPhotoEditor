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

        // (1) Rotate/Flip
        var rotated = ApplyRotationAndFlip(bitmap, editState.Rotation, editState.FlipHorizontal, editState.FlipVertical);

        // (2) Segmentation + Background Blur (BR13.1, BR13.4) — runs on the rotated image,
        // before crop, so the full subject is available for segmentation.
        var blurStrength = editState.Adjustments.GetValueOrDefault(AdjustmentType.PortraitBlur, 0);
        var blurred = blurStrength > 0
            ? ApplyPortraitBlur(rotated, blurStrength)
            : rotated;

        // (3) Crop
        var cropped = ApplyCrop(blurred, editState.Crop);

        // (4) Adjustments (color/tone) — applied via color filter matrix
        var adjusted = ApplyAdjustments(cropped, editState.Adjustments);

        // Encode to requested format
        var encoded = Encode(adjusted, options);
        adjusted.Dispose();
        if (!ReferenceEquals(adjusted, cropped)) cropped.Dispose();
        if (!ReferenceEquals(cropped, blurred)) cropped.Dispose();
        if (!ReferenceEquals(blurred, rotated)) blurred.Dispose();
        if (!ReferenceEquals(rotated, bitmap)) rotated.Dispose();

        return Task.FromResult(encoded);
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
        // Build a combined color matrix from all color/tone adjustments (including Dehaze,
        // approximated as a contrast+desaturation-of-haze operation).
        var matrix = BuildColorMatrix(adjustments);

        var colorAdjusted = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(colorAdjusted))
        using (var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(matrix) })
        {
            canvas.DrawBitmap(source, 0, 0, paint);
        }

        // Clarity/Texture: local-contrast enhancement via unsharp-mask-style filter (BR12.1).
        var clarity = adjustments.GetValueOrDefault(AdjustmentType.Clarity);
        var texture = adjustments.GetValueOrDefault(AdjustmentType.Texture);
        var detailEnhanced = (clarity != 0 || texture != 0)
            ? ApplyClarityAndTexture(colorAdjusted, clarity, texture)
            : colorAdjusted;

        // Film Grain: per-pixel noise overlay (BR12.1).
        var grain = adjustments.GetValueOrDefault(AdjustmentType.FilmGrain);
        var result = grain != 0
            ? ApplyFilmGrain(detailEnhanced, grain)
            : detailEnhanced;

        if (!ReferenceEquals(result, detailEnhanced) && !ReferenceEquals(detailEnhanced, colorAdjusted))
            detailEnhanced.Dispose();
        if (!ReferenceEquals(colorAdjusted, result) && !ReferenceEquals(colorAdjusted, detailEnhanced))
            colorAdjusted.Dispose();

        return result;
    }

    /// <summary>
    /// Approximates Clarity (mid-tone local contrast) and Texture (fine-detail enhancement)
    /// using an unsharp-mask technique: blur the image slightly, then blend the difference
    /// between original and blurred back into the original, scaled by the adjustment strength.
    /// </summary>
    private static SKBitmap ApplyClarityAndTexture(SKBitmap source, double clarity, double texture)
    {
        // Clarity uses a wider blur radius (broader local contrast); Texture uses a narrower
        // radius (fine detail). Combine their strengths into one unsharp pass for simplicity.
        var strength = (float)((clarity + texture) / 200.0); // normalize combined [-200,200] -> [-1,1]
        var sigma = 4f;

        using var blurred = new SKBitmap(source.Width, source.Height);
        using (var canvas = new SKCanvas(blurred))
        using (var blurPaint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(sigma, sigma) })
        {
            canvas.DrawBitmap(source, 0, 0, blurPaint);
        }

        var result = new SKBitmap(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                var orig = source.GetPixel(x, y);
                var blur = blurred.GetPixel(x, y);

                byte Enhance(byte o, byte b)
                {
                    var diff = o - b;
                    var enhanced = o + diff * strength;
                    return (byte)Math.Clamp(enhanced, 0, 255);
                }

                result.SetPixel(x, y, new SKColor(
                    Enhance(orig.Red, blur.Red),
                    Enhance(orig.Green, blur.Green),
                    Enhance(orig.Blue, blur.Blue),
                    orig.Alpha));
            }
        }

        return result;
    }

    /// <summary>
    /// Applies a film grain effect: per-pixel random noise overlay, intensity scaled by the
    /// FilmGrain adjustment value (BR12.1). Uses a fixed seed derived from image dimensions
    /// for deterministic output per BR11.2 (same input always produces same grain pattern).
    /// </summary>
    private static SKBitmap ApplyFilmGrain(SKBitmap source, double grainAmount)
    {
        var intensity = (float)(Math.Abs(grainAmount) / 100.0 * 40.0); // max +/-40 per-channel noise
        var rng = new Random(source.Width * 397 + source.Height); // deterministic seed (BR11.2)

        var result = new SKBitmap(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                var pixel = source.GetPixel(x, y);
                var noise = (float)((rng.NextDouble() * 2 - 1) * intensity);

                byte Add(byte channel) => (byte)Math.Clamp(channel + noise, 0, 255);

                result.SetPixel(x, y, new SKColor(Add(pixel.Red), Add(pixel.Green), Add(pixel.Blue), pixel.Alpha));
            }
        }

        return result;
    }

    private static float[] BuildColorMatrix(IReadOnlyDictionary<AdjustmentType, double> adjustments)
    {
        // Start with identity matrix (4x5 row-major)
        float[] matrix =
        [
            1, 0, 0, 0, 0,
            0, 1, 0, 0, 0,
            0, 0, 1, 0, 0,
            0, 0, 0, 1, 0
        ];

        // Brightness: offset all channels
        var brightness = (float)(adjustments.GetValueOrDefault(AdjustmentType.Brightness) / 100.0 * 0.5);
        matrix[4] += brightness;
        matrix[9] += brightness;
        matrix[14] += brightness;

        // Contrast: scale around 0.5
        var contrast = 1f + (float)(adjustments.GetValueOrDefault(AdjustmentType.Contrast) / 100.0);
        var t = (1f - contrast) / 2f;
        matrix[0] *= contrast; matrix[4] += t;
        matrix[6] *= contrast; matrix[9] += t;
        matrix[12] *= contrast; matrix[14] += t;

        // Exposure: multiplicative
        var exposure = (float)Math.Pow(2, adjustments.GetValueOrDefault(AdjustmentType.Exposure) / 100.0);
        matrix[0] *= exposure;
        matrix[6] *= exposure;
        matrix[12] *= exposure;

        // Saturation
        var sat = 1f + (float)(adjustments.GetValueOrDefault(AdjustmentType.Saturation) / 100.0);
        var invSat = 1f - sat;
        var rW = 0.3086f; var gW = 0.6094f; var bW = 0.0820f;
        matrix[0] = rW * invSat + sat * matrix[0];
        matrix[1] = gW * invSat;
        matrix[2] = bW * invSat;
        matrix[5] = rW * invSat;
        matrix[6] = gW * invSat + sat * matrix[6];
        matrix[7] = bW * invSat;
        matrix[10] = rW * invSat;
        matrix[11] = gW * invSat;
        matrix[12] = bW * invSat + sat * matrix[12];

        // Temperature (warm/cool shift): adjust R and B channels
        var temp = (float)(adjustments.GetValueOrDefault(AdjustmentType.Temperature) / 100.0 * 0.3);
        matrix[4] += temp;      // add to red
        matrix[14] -= temp;     // subtract from blue

        // Dehaze (BR12.1): approximated as a combined contrast boost + slight desaturation
        // reduction of the "milky" haze look. Positive = remove haze (more contrast, deeper
        // blacks); negative = add haze (less contrast, lifted blacks/washed out).
        var dehaze = (float)(adjustments.GetValueOrDefault(AdjustmentType.Dehaze) / 100.0);
        var dehazeContrast = 1f + dehaze * 0.4f;
        var dehazeT = (1f - dehazeContrast) / 2f;
        matrix[0] *= dehazeContrast; matrix[4] += dehazeT;
        matrix[6] *= dehazeContrast; matrix[9] += dehazeT;
        matrix[12] *= dehazeContrast; matrix[14] += dehazeT;

        return matrix;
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
