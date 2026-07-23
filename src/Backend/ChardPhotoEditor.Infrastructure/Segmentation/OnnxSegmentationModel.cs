using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.Extensions.Logging;

namespace ChardPhotoEditor.Infrastructure.Segmentation;

/// <summary>
/// ONNX Runtime-based implementation of person/subject segmentation for PortraitBlur (BR13).
///
/// MODEL FILE REQUIRED (not included in source control): expects a portrait/selfie
/// segmentation model in ONNX format at Models/selfie_segmentation.onnx, taking a
/// [1, 3, H, W] float32 RGB tensor (normalized 0-1) and producing a [1, 1, H, W]
/// float32 foreground-probability mask.
///
/// Recommended model: MediaPipe Selfie Segmentation (Apache 2.0 licensed, free for any
/// use), converted to ONNX. Place the .onnx file at the configured ModelPath before
/// enabling PortraitBlur in production. Until the model file is present, IsAvailable
/// returns false and TrySegment returns null — callers fall back to "no blur applied"
/// per BR13.3, so the application remains fully functional without the model.
/// </summary>
public sealed class OnnxSegmentationModel : ISegmentationModel, IDisposable
{
    private const int ModelInputSize = 256; // Typical MediaPipe Selfie Segmentation input resolution

    private readonly ILogger<OnnxSegmentationModel> _logger;
    private readonly InferenceSession? _session;

    public bool IsAvailable => _session is not null;

    public OnnxSegmentationModel(ILogger<OnnxSegmentationModel> logger, string modelPath)
    {
        _logger = logger;

        if (!File.Exists(modelPath))
        {
            _logger.LogWarning(
                "Segmentation model not found at {ModelPath}. PortraitBlur will be unavailable " +
                "(BR13.3 fail-safe: renders proceed without blur). Download a portrait segmentation " +
                "ONNX model (e.g., MediaPipe Selfie Segmentation) and place it at this path to enable it.",
                modelPath);
            _session = null;
            return;
        }

        try
        {
            _session = new InferenceSession(modelPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load segmentation model from {ModelPath}. PortraitBlur will be unavailable.", modelPath);
            _session = null;
        }
    }

    public float[,]? TrySegment(byte[] rgbaPixels, int width, int height)
    {
        if (_session is null)
            return null;

        try
        {
            var input = PreprocessToTensor(rgbaPixels, width, height);
            var inputName = _session.InputMetadata.Keys.First();
            using var results = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(inputName, input) });
            var outputTensor = results.First().AsTensor<float>();

            return PostprocessMask(outputTensor, width, height);
        }
        catch (Exception ex)
        {
            // BR13.3: any segmentation failure falls back to "no blur applied" — never
            // propagate as a user-facing error.
            _logger.LogWarning(ex, "Segmentation inference failed; falling back to no blur.");
            return null;
        }
    }

    private static DenseTensor<float> PreprocessToTensor(byte[] rgbaPixels, int width, int height)
    {
        // Resize/normalize to the model's expected [1, 3, ModelInputSize, ModelInputSize] input.
        // A production implementation would resize the actual image (e.g., via SkiaSharp) before
        // extracting pixels; this method assumes rgbaPixels is already at the target dimensions
        // for simplicity, with real resizing handled by the caller (SkiaSharpRenderer).
        var tensor = new DenseTensor<float>([1, 3, ModelInputSize, ModelInputSize]);

        for (int y = 0; y < ModelInputSize; y++)
        {
            for (int x = 0; x < ModelInputSize; x++)
            {
                var srcX = Math.Min(x * width / ModelInputSize, width - 1);
                var srcY = Math.Min(y * height / ModelInputSize, height - 1);
                var idx = (srcY * width + srcX) * 4;

                tensor[0, 0, y, x] = rgbaPixels[idx] / 255f;     // R
                tensor[0, 1, y, x] = rgbaPixels[idx + 1] / 255f; // G
                tensor[0, 2, y, x] = rgbaPixels[idx + 2] / 255f; // B
            }
        }

        return tensor;
    }

    private static float[,] PostprocessMask(Tensor<float> outputTensor, int targetWidth, int targetHeight)
    {
        // Upscale the model's [1,1,ModelInputSize,ModelInputSize] output mask back to the
        // original image dimensions via nearest-neighbor sampling.
        var mask = new float[targetHeight, targetWidth];

        for (int y = 0; y < targetHeight; y++)
        {
            for (int x = 0; x < targetWidth; x++)
            {
                var srcX = Math.Min(x * ModelInputSize / targetWidth, ModelInputSize - 1);
                var srcY = Math.Min(y * ModelInputSize / targetHeight, ModelInputSize - 1);
                mask[y, x] = outputTensor[0, 0, srcY, srcX];
            }
        }

        return mask;
    }

    public void Dispose() => _session?.Dispose();
}
