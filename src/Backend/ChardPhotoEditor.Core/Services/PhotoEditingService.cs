using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Services;

/// <summary>
/// Coarse-grained service orchestrating PhotoLibrary + EditEngine + RenderExport,
/// enforcing ownership checks (BR9.1) before delegating to component logic
/// (per application-design/services.md orchestration pattern).
/// </summary>
public sealed class PhotoEditingService
{
    private readonly IPhotoLibrary _photoLibrary;
    private readonly IEditEngine _editEngine;
    private readonly IImageRenderer _renderer;
    private readonly IPhotoRepository _photoRepo;
    private readonly IPresetRepository _presetRepo;

    public PhotoEditingService(
        IPhotoLibrary photoLibrary,
        IEditEngine editEngine,
        IImageRenderer renderer,
        IPhotoRepository photoRepo,
        IPresetRepository presetRepo)
    {
        _photoLibrary = photoLibrary;
        _editEngine = editEngine;
        _renderer = renderer;
        _photoRepo = photoRepo;
        _presetRepo = presetRepo;
    }

    // --- Photo Library Operations ---

    public Task<Photo> UploadPhotoAsync(Guid userId, byte[] fileBytes, string fileName, string contentType, CancellationToken ct = default) =>
        _photoLibrary.UploadPhotoAsync(userId, fileBytes, fileName, contentType, ct);

    public async Task<IReadOnlyList<Photo>> ListPhotosAsync(Guid userId, CancellationToken ct = default) =>
        await _photoLibrary.ListPhotosAsync(userId, ct);

    public async Task<Photo> GetPhotoAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await RequireOwnershipAsync(userId, photoId, ct);
        return photo;
    }

    public async Task DeletePhotoAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        await _photoLibrary.DeletePhotoAsync(photoId, ct);
    }

    public async Task<byte[]> GetThumbnailAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _photoLibrary.GetThumbnailAsync(photoId, ct);
    }

    // --- Editing Operations ---

    public async Task<EditState> GetCurrentEditStateAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.GetCurrentEditStateAsync(photoId, ct);
    }

    public async Task<EditState> CropPhotoAsync(Guid userId, Guid photoId, CropRegion cropRegion, CancellationToken ct = default)
    {
        var photo = await RequireOwnershipAsync(userId, photoId, ct);
        // Use the renderer to get image dimensions (avoids Core referencing SkiaSharp directly).
        var dims = await _renderer.GetImageDimensionsAsync(photo.OriginalImageData, ct);
        return await _editEngine.CropPhotoAsync(photoId, cropRegion, dims.Width, dims.Height, ct);
    }

    public async Task<EditState> RotatePhotoAsync(Guid userId, Guid photoId, double angleDegrees, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.RotatePhotoAsync(photoId, angleDegrees, ct);
    }

    public async Task<EditState> FlipPhotoAsync(Guid userId, Guid photoId, bool? flipHorizontal, bool? flipVertical, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.FlipPhotoAsync(photoId, flipHorizontal, flipVertical, ct);
    }

    public async Task<EditState> SetAdjustmentAsync(Guid userId, Guid photoId, AdjustmentType type, double value, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.SetAdjustmentAsync(photoId, type, value, ct);
    }

    public async Task<EditState> ResetAdjustmentAsync(Guid userId, Guid photoId, AdjustmentType type, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.ResetAdjustmentAsync(photoId, type, ct);
    }

    public async Task<EditState> ResetAllAdjustmentsAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.ResetAllAdjustmentsAsync(photoId, ct);
    }

    public async Task<EditState> UndoAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.UndoAsync(photoId, ct);
    }

    public async Task<EditState> RedoAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.RedoAsync(photoId, ct);
    }

    public async Task<EditState> RevertToOriginalAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.RevertToOriginalAsync(photoId, ct);
    }

    // --- Preset Operations ---

    public async Task<EditState> ApplyPresetAsync(Guid userId, Guid photoId, Guid presetId, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.ApplyPresetAsync(photoId, presetId, ct);
    }

    public async Task<EditState> SetPresetIntensityAsync(Guid userId, Guid photoId, double intensity, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.SetPresetIntensityAsync(photoId, intensity, ct);
    }

    public async Task<Guid> SavePresetAsync(Guid userId, Guid photoId, string presetName, CancellationToken ct = default)
    {
        await RequireOwnershipAsync(userId, photoId, ct);
        return await _editEngine.SavePresetAsync(photoId, userId, presetName, ct);
    }

    public Task RenamePresetAsync(Guid userId, Guid presetId, string newName, CancellationToken ct = default) =>
        _editEngine.RenamePresetAsync(presetId, newName, ct);

    public Task DeletePresetAsync(Guid userId, Guid presetId, CancellationToken ct = default) =>
        _editEngine.DeletePresetAsync(presetId, ct);

    public Task<Guid> ImportPresetAsync(Guid userId, byte[] fileBytes, CancellationToken ct = default) =>
        _editEngine.ImportPresetAsync(userId, fileBytes, ct);

    public Task<byte[]> ExportPresetAsync(Guid userId, Guid presetId, CancellationToken ct = default) =>
        _editEngine.ExportPresetAsync(presetId, ct);

    public Task<IReadOnlyList<Preset>> ListPresetsAsync(Guid userId, CancellationToken ct = default) =>
        _editEngine.ListPresetsAsync(userId, ct);

    // --- Export Operations ---

    public async Task<byte[]> ExportPhotoAsync(Guid userId, Guid photoId, ExportFormat format, int quality, CancellationToken ct = default)
    {
        var photo = await RequireOwnershipAsync(userId, photoId, ct);
        var editState = await _editEngine.GetCurrentEditStateAsync(photoId, ct);

        // Per approved change: presets never mutate manual Adjustments — blend the
        // preset's values on top of manual values at PresetIntensity% at render time only.
        var appliedPreset = editState.AppliedPresetId is { } presetId
            ? await _presetRepo.GetByIdAsync(presetId, ct)
            : null;
        var effectiveAdjustments = PresetBlend.ComputeEffectiveAdjustments(
            editState.Adjustments, appliedPreset, editState.PresetIntensity);
        var renderState = editState with { Adjustments = effectiveAdjustments };

        var options = new RenderOptions(format, quality);
        return await _renderer.RenderFinalAsync(photo.OriginalImageData, renderState, options, ct);
    }

    // --- Ownership Check (BR9.1) ---

    public async Task<(int Width, int Height)> GetImageDimensionsAsync(Guid userId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await RequireOwnershipAsync(userId, photoId, ct);
        return await _renderer.GetImageDimensionsAsync(photo.OriginalImageData, ct);
    }

    private async Task<Photo> RequireOwnershipAsync(Guid userId, Guid photoId, CancellationToken ct)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId, ct)
            ?? throw new NotFoundException($"Photo '{photoId}' not found.");

        if (photo.OwnerUserId != userId)
            throw new AuthorizationException("You do not have access to this photo.");

        return photo;
    }
}
