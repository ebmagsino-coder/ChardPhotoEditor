using ChardPhotoEditor.Infrastructure.Segmentation;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChardPhotoEditor.Tests.Infrastructure;

/// <summary>
/// Tests for the segmentation model fail-safe behavior (BR13.3): when the model file
/// is missing or fails to load, PortraitBlur must have no effect rather than error.
/// </summary>
public sealed class SegmentationFallbackTests
{
    [Fact]
    public void MissingModelFile_IsAvailable_ReturnsFalse()
    {
        var model = new OnnxSegmentationModel(NullLogger<OnnxSegmentationModel>.Instance, "nonexistent-path.onnx");
        Assert.False(model.IsAvailable);
    }

    [Fact]
    public void MissingModelFile_TrySegment_ReturnsNull()
    {
        var model = new OnnxSegmentationModel(NullLogger<OnnxSegmentationModel>.Instance, "nonexistent-path.onnx");
        var result = model.TrySegment(new byte[400], 10, 10);
        Assert.Null(result); // BR13.3: fail-safe default, never throws
    }
}
