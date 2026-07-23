namespace ChardPhotoEditor.Core.Domain;

/// <summary>
/// The current, reconstructable edit state of a photo: crop, rotation, flip, and adjustments.
/// Immutable value object (per functional-design/domain-entities.md).
/// </summary>
public sealed record EditState
{
    public CropRegion? Crop { get; init; }
    public double Rotation { get; init; } = 0;
    public bool FlipHorizontal { get; init; } = false;
    public bool FlipVertical { get; init; } = false;

    /// <summary>
    /// All 10 adjustment types, always fully populated (default 0 each) per BR1.1.
    /// These are the user's MANUAL slider values only — applying a preset never
    /// modifies this dictionary (BR4, revised per approved change: presets no longer
    /// overwrite adjustments; they blend in at render time instead).
    /// </summary>
    public IReadOnlyDictionary<AdjustmentType, double> Adjustments { get; init; } = DefaultAdjustments();

    public Guid? AppliedPresetId { get; init; }

    /// <summary>
    /// Preset blend intensity, [0, 100]. 0 = preset has no visual effect (manual
    /// adjustments only); 100 = preset's defined adjustment values fully replace the
    /// manual values AT RENDER TIME ONLY (manual values themselves are never mutated).
    /// Only meaningful when <see cref="AppliedPresetId"/> is set. Default 100 (a
    /// freshly-applied preset shows at full strength until the user dials it back).
    /// </summary>
    public double PresetIntensity { get; init; } = 100.0;

    public static IReadOnlyDictionary<AdjustmentType, double> DefaultAdjustments() =>
        Enum.GetValues<AdjustmentType>().ToDictionary(t => t, _ => 0.0);

    /// <summary>
    /// The default edit state for a freshly uploaded photo: no crop, no rotation,
    /// no flip, all adjustments at 0.
    /// </summary>
    public static EditState Default => new()
    {
        Crop = null,
        Rotation = 0,
        FlipHorizontal = false,
        FlipVertical = false,
        Adjustments = DefaultAdjustments(),
        AppliedPresetId = null
    };

    public EditState WithAdjustment(AdjustmentType type, double value)
    {
        var updated = new Dictionary<AdjustmentType, double>(Adjustments) { [type] = value };
        return this with { Adjustments = updated };
    }
}
