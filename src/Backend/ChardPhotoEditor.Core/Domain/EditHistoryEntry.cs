using System.Text.Json;

namespace ChardPhotoEditor.Core.Domain;

public enum EditChangeType
{
    CropChanged,
    RotationChanged,
    FlipChanged,
    AdjustmentChanged,
    PresetApplied,
    RevertedToOriginal,
    PresetIntensityChanged,
    AdjustmentsBulkReset
}

/// <summary>
/// A single delta-based undo/redo history entry (per business-rules.md BR7, delta model).
/// DeltaPayload is a JSON-serialized shape matching the ChangeType — see delta payload
/// records below for the strongly-typed shapes serialized into/out of this field.
/// </summary>
public sealed record EditHistoryEntry
{
    public Guid EntryId { get; init; }
    public Guid PhotoId { get; init; }
    public int SequenceNumber { get; init; }
    public EditChangeType ChangeType { get; init; }
    public required string DeltaPayload { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Marks the entry the photo's edit state is currently positioned at (for redo support).
    /// Only one entry per photo has this true at any time (or none, if at the original state).
    /// </summary>
    public bool IsCurrentPosition { get; init; }
}

/// <summary>Delta payload for CropChanged entries.</summary>
public sealed record CropChangedDelta(CropRegion? OldRegion, CropRegion? NewRegion)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static CropChangedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<CropChangedDelta>(json)
        ?? throw new InvalidOperationException("Invalid CropChangedDelta payload");
}

/// <summary>Delta payload for RotationChanged entries.</summary>
public sealed record RotationChangedDelta(double OldRotation, double NewRotation)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static RotationChangedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<RotationChangedDelta>(json)
        ?? throw new InvalidOperationException("Invalid RotationChangedDelta payload");
}

/// <summary>Delta payload for FlipChanged entries.</summary>
public sealed record FlipChangedDelta(bool OldFlipHorizontal, bool NewFlipHorizontal, bool OldFlipVertical, bool NewFlipVertical)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static FlipChangedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<FlipChangedDelta>(json)
        ?? throw new InvalidOperationException("Invalid FlipChangedDelta payload");
}

/// <summary>Delta payload for a single AdjustmentChanged entry.</summary>
public sealed record AdjustmentChangedDelta(AdjustmentType Type, double OldValue, double NewValue)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static AdjustmentChangedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<AdjustmentChangedDelta>(json)
        ?? throw new InvalidOperationException("Invalid AdjustmentChangedDelta payload");
}

/// <summary>A single adjustment's before/after value, used within <see cref="AdjustmentsBulkResetDelta"/>.</summary>
public sealed record AdjustmentValueChange(double OldValue, double NewValue);

/// <summary>
/// Delta payload for PresetApplied entries (revised per approved change: presets no
/// longer overwrite adjustments — they only set which preset is active and at what
/// intensity; the manual Adjustments dictionary is never touched by this delta).
/// </summary>
public sealed record PresetAppliedDelta(
    Guid PresetId,
    Guid? OldAppliedPresetId,
    double OldIntensity,
    double NewIntensity)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static PresetAppliedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<PresetAppliedDelta>(json)
        ?? throw new InvalidOperationException("Invalid PresetAppliedDelta payload");
}

/// <summary>Delta payload for PresetIntensityChanged entries: adjusting the 0-100 blend slider for the currently applied preset.</summary>
public sealed record PresetIntensityChangedDelta(double OldIntensity, double NewIntensity)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static PresetIntensityChangedDelta FromJson(string json) =>
        JsonSerializer.Deserialize<PresetIntensityChangedDelta>(json)
        ?? throw new InvalidOperationException("Invalid PresetIntensityChangedDelta payload");
}

/// <summary>Delta payload for AdjustmentsBulkReset entries (e.g., ResetAllAdjustments): captures every changed adjustment atomically.</summary>
public sealed record AdjustmentsBulkResetDelta(IReadOnlyDictionary<AdjustmentType, AdjustmentValueChange> ChangedAdjustments)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static AdjustmentsBulkResetDelta FromJson(string json) =>
        JsonSerializer.Deserialize<AdjustmentsBulkResetDelta>(json)
        ?? throw new InvalidOperationException("Invalid AdjustmentsBulkResetDelta payload");
}

/// <summary>
/// Delta payload for RevertedToOriginal entries: captures the full prior state so
/// the revert action can itself be undone (BR7.5).
/// </summary>
public sealed record RevertedToOriginalDelta(EditState PriorState)
{
    public string ToJson() => JsonSerializer.Serialize(this);
    public static RevertedToOriginalDelta FromJson(string json) =>
        JsonSerializer.Deserialize<RevertedToOriginalDelta>(json)
        ?? throw new InvalidOperationException("Invalid RevertedToOriginalDelta payload");
}
