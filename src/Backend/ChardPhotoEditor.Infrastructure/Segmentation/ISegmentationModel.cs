namespace ChardPhotoEditor.Infrastructure.Segmentation;

/// <summary>
/// Abstraction over the ML-based subject/background segmentation model (BR13.1-BR13.3).
/// Implemented by <see cref="OnnxSegmentationModel"/> using ONNX Runtime.
/// </summary>
public interface ISegmentationModel
{
    /// <summary>
    /// Produces a per-pixel foreground probability mask (values 0.0-1.0, where 1.0 = fully
    /// foreground/subject, 0.0 = fully background) for the given RGBA pixel buffer.
    /// Returns null if segmentation could not be performed (model unavailable, inference
    /// error, or no clear subject detected) — callers MUST treat null as "skip blur" (BR13.3
    /// fail-safe default), never as an error to surface to the user.
    /// </summary>
    float[,]? TrySegment(byte[] rgbaPixels, int width, int height);

    /// <summary>True if the model was successfully loaded and is ready for inference.</summary>
    bool IsAvailable { get; }
}
