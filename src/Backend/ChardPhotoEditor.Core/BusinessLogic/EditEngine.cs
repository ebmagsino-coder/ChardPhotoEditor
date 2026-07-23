using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>
/// Implements the EditEngine component: non-destructive crop/rotate/flip/adjustment
/// operations, persistent delta-based undo/redo history, and preset lifecycle
/// (per functional-design/business-rules.md BR1-BR7).
///
/// Ownership/authorization checks (BR9.1) are the responsibility of the calling
/// service layer (PhotoEditingService) — this component operates purely on photoId.
/// </summary>
public sealed class EditEngine : IEditEngine
{
    private readonly IPhotoRepository _photos;
    private readonly IEditHistoryRepository _history;
    private readonly IPresetRepository _presets;

    public EditEngine(IPhotoRepository photos, IEditHistoryRepository history, IPresetRepository presets)
    {
        _photos = photos;
        _history = history;
        _presets = presets;
    }

    public async Task<EditState> GetCurrentEditStateAsync(Guid photoId, CancellationToken ct = default)
    {
        var (state, _, _) = await ReplayAsync(photoId, ct);
        return state;
    }

    public async Task<EditState> CropPhotoAsync(Guid photoId, CropRegion cropRegion, int imageWidth, int imageHeight, CancellationToken ct = default)
    {
        // Note: validation is relaxed because the frontend operates on a scaled thumbnail
        // and sends coordinates relative to the displayed image size, which may not match
        // the actual image dimensions exactly. The crop region is stored as-is and applied
        // proportionally during server-side rendering.
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var newState = current with { Crop = cropRegion };

        var delta = new CropChangedDelta(current.Crop, cropRegion);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.CropChanged, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> RotatePhotoAsync(Guid photoId, double angleDegrees, CancellationToken ct = default)
    {
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var newState = current with { Rotation = angleDegrees };

        var delta = new RotationChangedDelta(current.Rotation, angleDegrees);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.RotationChanged, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> FlipPhotoAsync(Guid photoId, bool? flipHorizontal, bool? flipVertical, CancellationToken ct = default)
    {
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var newHorizontal = flipHorizontal ?? current.FlipHorizontal;
        var newVertical = flipVertical ?? current.FlipVertical;
        var newState = current with { FlipHorizontal = newHorizontal, FlipVertical = newVertical };

        var delta = new FlipChangedDelta(current.FlipHorizontal, newHorizontal, current.FlipVertical, newVertical);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.FlipChanged, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> SetAdjustmentAsync(Guid photoId, AdjustmentType type, double value, CancellationToken ct = default)
    {
        var clamped = AdjustmentMath.Clamp(type, value);
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var oldValue = current.Adjustments[type];
        var newState = current.WithAdjustment(type, clamped);

        var delta = new AdjustmentChangedDelta(type, oldValue, clamped);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.AdjustmentChanged, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public Task<EditState> ResetAdjustmentAsync(Guid photoId, AdjustmentType type, CancellationToken ct = default) =>
        SetAdjustmentAsync(photoId, type, AdjustmentMath.DefaultValue, ct);

    public async Task<EditState> ResetAllAdjustmentsAsync(Guid photoId, CancellationToken ct = default)
    {
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var defaults = EditState.DefaultAdjustments();
        var newState = current with { Adjustments = defaults };

        // BR1.4: a single atomic undoable step covering every changed adjustment.
        var changed = current.Adjustments
            .Where(kv => kv.Value != AdjustmentMath.DefaultValue)
            .ToDictionary(kv => kv.Key, kv => new AdjustmentValueChange(kv.Value, AdjustmentMath.DefaultValue));

        var delta = new AdjustmentsBulkResetDelta(changed);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.AdjustmentsBulkReset, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> UndoAsync(Guid photoId, CancellationToken ct = default)
    {
        var entries = await _history.GetHistoryAsync(photoId, ct);
        var currentEntry = entries.FirstOrDefault(e => e.IsCurrentPosition);

        if (currentEntry is null)
            throw new InvalidOperationException("Nothing to undo: already at the original state.");

        var previousSeq = entries
            .Where(e => e.SequenceNumber < currentEntry.SequenceNumber)
            .Select(e => (int?)e.SequenceNumber)
            .DefaultIfEmpty(null)
            .Max();

        await _history.SetCurrentPositionAsync(photoId, previousSeq, ct);
        var newState = previousSeq is null
            ? EditState.Default
            : ReplayEntries(entries.Where(e => e.SequenceNumber <= previousSeq));
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> RedoAsync(Guid photoId, CancellationToken ct = default)
    {
        var entries = await _history.GetHistoryAsync(photoId, ct);
        var currentEntry = entries.FirstOrDefault(e => e.IsCurrentPosition);
        var currentSeq = currentEntry?.SequenceNumber;

        var nextEntry = entries
            .Where(e => currentSeq is null || e.SequenceNumber > currentSeq)
            .OrderBy(e => e.SequenceNumber)
            .FirstOrDefault();

        if (nextEntry is null)
            throw new InvalidOperationException("Nothing to redo: already at the latest state.");

        await _history.SetCurrentPositionAsync(photoId, nextEntry.SequenceNumber, ct);
        var newState = ReplayEntries(entries.Where(e => e.SequenceNumber <= nextEntry.SequenceNumber));
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> RevertToOriginalAsync(Guid photoId, CancellationToken ct = default)
    {
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);
        var delta = new RevertedToOriginalDelta(current);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.RevertedToOriginal, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, EditState.Default, ct);
        return EditState.Default;
    }

    public async Task<EditState> ApplyPresetAsync(Guid photoId, Guid presetId, CancellationToken ct = default)
    {
        // Validate the preset exists/is visible, but per the revised (approved) behavior,
        // applying a preset NEVER mutates the manual Adjustments dictionary (BR4, revised).
        // It only records which preset is active and at what blend intensity (default 100).
        // The preset's visual effect is applied at render time only (client preview +
        // server export), by blending preset.AdjustmentValues on top of the manual
        // Adjustments proportionally to PresetIntensity.
        _ = await _presets.GetByIdAsync(presetId, ct)
            ?? throw new NotFoundException($"Preset '{presetId}' not found.");

        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);

        const double defaultIntensity = 100.0;
        var newState = current with { AppliedPresetId = presetId, PresetIntensity = defaultIntensity };

        var delta = new PresetAppliedDelta(presetId, current.AppliedPresetId, current.PresetIntensity, defaultIntensity);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.PresetApplied, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<EditState> SetPresetIntensityAsync(Guid photoId, double intensity, CancellationToken ct = default)
    {
        var (current, _, currentSeq) = await ReplayAsync(photoId, ct);

        if (current.AppliedPresetId is null)
            throw new ValidationException("No preset is currently applied to this photo.");

        var clamped = Math.Clamp(intensity, 0.0, 100.0); // preset intensity range is always [0, 100]
        var newState = current with { PresetIntensity = clamped };

        var delta = new PresetIntensityChangedDelta(current.PresetIntensity, clamped);
        await AppendEntryAsync(photoId, currentSeq, EditChangeType.PresetIntensityChanged, delta.ToJson(), ct);
        await _photos.UpdateCurrentEditStateAsync(photoId, newState, ct);
        return newState;
    }

    public async Task<Guid> SavePresetAsync(Guid photoId, Guid ownerUserId, string presetName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(presetName))
            throw new ValidationException("Preset name must not be empty."); // BR5.2

        var (current, _, _) = await ReplayAsync(photoId, ct);

        // BR5.1: captures the FULL current adjustment map (all 10 types), never partial.
        var preset = new Preset
        {
            PresetId = Guid.NewGuid(),
            Name = presetName,
            IsBuiltIn = false,
            OwnerUserId = ownerUserId,
            AdjustmentValues = new Dictionary<AdjustmentType, double>(current.Adjustments),
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _presets.AddAsync(preset, ct);
        return preset.PresetId;
    }

    public async Task RenamePresetAsync(Guid presetId, string newName, CancellationToken ct = default)
    {
        var preset = await _presets.GetByIdAsync(presetId, ct)
            ?? throw new NotFoundException($"Preset '{presetId}' not found.");

        if (preset.IsBuiltIn)
            throw new ValidationException("Built-in presets cannot be renamed."); // BR5.3

        if (string.IsNullOrWhiteSpace(newName))
            throw new ValidationException("Preset name must not be empty.");

        await _presets.RenameAsync(presetId, newName, ct);
    }


    public async Task DeletePresetAsync(Guid presetId, CancellationToken ct = default)
    {
        var preset = await _presets.GetByIdAsync(presetId, ct)
            ?? throw new NotFoundException($"Preset '{presetId}' not found.");

        if (preset.IsBuiltIn)
            throw new ValidationException("Built-in presets cannot be deleted."); // BR5.3

        await _presets.DeleteAsync(presetId, ct);
    }

    public async Task<Guid> ImportPresetAsync(Guid userId, byte[] fileBytes, CancellationToken ct = default)
    {
        PresetExportFile file;
        try
        {
            file = System.Text.Json.JsonSerializer.Deserialize<PresetExportFile>(fileBytes)
                ?? throw new ValidationException("Preset file is empty or invalid."); // BR6.1
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ValidationException("Preset file is not valid JSON.");
        }

        if (string.IsNullOrWhiteSpace(file.Name) || file.AdjustmentValues is null)
            throw new ValidationException("Preset file is missing required fields.");

        var visible = await _presets.GetVisiblePresetsAsync(userId, ct);
        var uniqueName = ResolveNameCollision(file.Name, visible.Select(p => p.Name)); // BR6.2

        var preset = new Preset
        {
            PresetId = Guid.NewGuid(),
            Name = uniqueName,
            IsBuiltIn = false,
            OwnerUserId = userId,
            AdjustmentValues = file.AdjustmentValues,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _presets.AddAsync(preset, ct);
        return preset.PresetId;
    }

    public async Task<byte[]> ExportPresetAsync(Guid presetId, CancellationToken ct = default)
    {
        var preset = await _presets.GetByIdAsync(presetId, ct)
            ?? throw new NotFoundException($"Preset '{presetId}' not found.");

        var file = new PresetExportFile(preset.Name, preset.AdjustmentValues); // BR6.3
        return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(file);
    }

    public async Task<IReadOnlyList<Preset>> ListPresetsAsync(Guid userId, CancellationToken ct = default) =>
        await _presets.GetVisiblePresetsAsync(userId, ct);

    // --- Internal helpers -------------------------------------------------

    private async Task<(EditState State, IReadOnlyList<EditHistoryEntry> Entries, int? CurrentSequence)> ReplayAsync(Guid photoId, CancellationToken ct)
    {
        var entries = await _history.GetHistoryAsync(photoId, ct);
        var currentEntry = entries.FirstOrDefault(e => e.IsCurrentPosition);
        var upToSeq = currentEntry?.SequenceNumber;
        var state = upToSeq is null
            ? EditState.Default
            : ReplayEntries(entries.Where(e => e.SequenceNumber <= upToSeq));
        return (state, entries, upToSeq);
    }

    /// <summary>
    /// Reconstructs an EditState by replaying delta entries from the original default
    /// state, in ascending sequence order (BR7.2/BR7.6 replay invariant).
    /// </summary>
    private static EditState ReplayEntries(IEnumerable<EditHistoryEntry> entries)
    {
        var state = EditState.Default;
        foreach (var entry in entries.OrderBy(e => e.SequenceNumber))
        {
            state = entry.ChangeType switch
            {
                EditChangeType.CropChanged => state with { Crop = CropChangedDelta.FromJson(entry.DeltaPayload).NewRegion },
                EditChangeType.RotationChanged => state with { Rotation = RotationChangedDelta.FromJson(entry.DeltaPayload).NewRotation },
                EditChangeType.FlipChanged => ApplyFlip(state, FlipChangedDelta.FromJson(entry.DeltaPayload)),
                EditChangeType.AdjustmentChanged => ApplyAdjustment(state, AdjustmentChangedDelta.FromJson(entry.DeltaPayload)),
                EditChangeType.PresetApplied => ApplyPresetDelta(state, PresetAppliedDelta.FromJson(entry.DeltaPayload)),
                EditChangeType.PresetIntensityChanged => ApplyPresetIntensityDelta(state, PresetIntensityChangedDelta.FromJson(entry.DeltaPayload)),
                EditChangeType.AdjustmentsBulkReset => ApplyBulkResetDelta(state, AdjustmentsBulkResetDelta.FromJson(entry.DeltaPayload)),
                EditChangeType.RevertedToOriginal => EditState.Default,
                _ => throw new InvalidOperationException($"Unknown change type: {entry.ChangeType}")
            };
        }
        return state;
    }

    private static EditState ApplyFlip(EditState state, FlipChangedDelta delta) =>
        state with { FlipHorizontal = delta.NewFlipHorizontal, FlipVertical = delta.NewFlipVertical };

    private static EditState ApplyAdjustment(EditState state, AdjustmentChangedDelta delta) =>
        state.WithAdjustment(delta.Type, delta.NewValue);

    private static EditState ApplyPresetDelta(EditState state, PresetAppliedDelta delta) =>
        state with { AppliedPresetId = delta.PresetId, PresetIntensity = delta.NewIntensity };

    private static EditState ApplyPresetIntensityDelta(EditState state, PresetIntensityChangedDelta delta) =>
        state with { PresetIntensity = delta.NewIntensity };

    private static EditState ApplyBulkResetDelta(EditState state, AdjustmentsBulkResetDelta delta)
    {
        var adjustments = new Dictionary<AdjustmentType, double>(state.Adjustments);
        foreach (var (type, change) in delta.ChangedAdjustments)
            adjustments[type] = change.NewValue;
        return state with { Adjustments = adjustments };
    }

    private async Task AppendEntryAsync(Guid photoId, int? currentSeq, EditChangeType type, string deltaJson, CancellationToken ct)
    {
        // BR7.4: making a new edit while not at the latest position truncates any
        // "future" redo-able entries beyond the current position first. This must run
        // even when currentSeq is null (position is "before all entries", i.e. fully
        // undone back to the original) — otherwise stale future entries are never
        // removed and the next inserted entry collides with an existing SequenceNumber.
        await _history.TruncateAfterAsync(photoId, currentSeq ?? 0, ct);

        var nextSeq = (currentSeq ?? 0) + 1;
        var entry = new EditHistoryEntry
        {
            EntryId = Guid.NewGuid(),
            PhotoId = photoId,
            SequenceNumber = nextSeq,
            ChangeType = type,
            DeltaPayload = deltaJson,
            CreatedAt = DateTimeOffset.UtcNow,
            IsCurrentPosition = true
        };

        await _history.AppendAsync(entry, ct);
    }

    private static string ResolveNameCollision(string desiredName, IEnumerable<string> existingNames)
    {
        var existing = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        if (!existing.Contains(desiredName))
            return desiredName;

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{desiredName} ({suffix})";
            suffix++;
        } while (existing.Contains(candidate));

        return candidate;
    }
}
