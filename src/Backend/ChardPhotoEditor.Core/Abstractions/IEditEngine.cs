using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface IEditEngine
{
    Task<EditState> GetCurrentEditStateAsync(Guid photoId, CancellationToken ct = default);
    Task<EditState> CropPhotoAsync(Guid photoId, CropRegion cropRegion, int imageWidth, int imageHeight, CancellationToken ct = default);
    Task<EditState> RotatePhotoAsync(Guid photoId, double angleDegrees, CancellationToken ct = default);
    Task<EditState> FlipPhotoAsync(Guid photoId, bool? flipHorizontal, bool? flipVertical, CancellationToken ct = default);
    Task<EditState> SetAdjustmentAsync(Guid photoId, AdjustmentType type, double value, CancellationToken ct = default);
    Task<EditState> ResetAdjustmentAsync(Guid photoId, AdjustmentType type, CancellationToken ct = default);
    Task<EditState> ResetAllAdjustmentsAsync(Guid photoId, CancellationToken ct = default);

    Task<EditState> UndoAsync(Guid photoId, CancellationToken ct = default);
    Task<EditState> RedoAsync(Guid photoId, CancellationToken ct = default);
    Task<EditState> RevertToOriginalAsync(Guid photoId, CancellationToken ct = default);

    Task<EditState> ApplyPresetAsync(Guid photoId, Guid presetId, CancellationToken ct = default);
    Task<EditState> SetPresetIntensityAsync(Guid photoId, double intensity, CancellationToken ct = default);
    Task<Guid> SavePresetAsync(Guid photoId, Guid ownerUserId, string presetName, CancellationToken ct = default);
    Task RenamePresetAsync(Guid presetId, string newName, CancellationToken ct = default);
    Task DeletePresetAsync(Guid presetId, CancellationToken ct = default);
    Task<Guid> ImportPresetAsync(Guid userId, byte[] fileBytes, CancellationToken ct = default);
    Task<byte[]> ExportPresetAsync(Guid presetId, CancellationToken ct = default);
    Task<IReadOnlyList<Preset>> ListPresetsAsync(Guid userId, CancellationToken ct = default);
}
