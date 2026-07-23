namespace ChardPhotoEditor.Core.Domain;

/// <summary>
/// A preset: a named, partial bundle of adjustment values. Per BR4.1, a preset may define
/// a value for any subset of the 10 adjustment types — types absent from
/// <see cref="AdjustmentValues"/> are "not touched" when the preset is applied (BR4.2).
/// </summary>
public sealed class Preset
{
    public Guid PresetId { get; init; }
    public required string Name { get; init; }

    /// <summary>Built-in presets are read-only/seeded; only custom presets can be renamed/deleted (BR5.3).</summary>
    public bool IsBuiltIn { get; init; }

    /// <summary>Null for built-in presets; set to the owning user for custom presets.</summary>
    public Guid? OwnerUserId { get; init; }

    /// <summary>
    /// Partial map of adjustment type -> value. Absent keys mean "this preset does not
    /// touch this adjustment" (BR4.1/BR4.2/BR6.1 sentinel/map-based model).
    /// </summary>
    public required IReadOnlyDictionary<AdjustmentType, double> AdjustmentValues { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>
/// The wire/file format used for preset import/export (BR6.1-BR6.3).
/// Kept separate from the domain <see cref="Preset"/> entity since export/import only
/// concerns Name + AdjustmentValues, never ownership/built-in flags/ids.
/// </summary>
public sealed record PresetExportFile(string Name, IReadOnlyDictionary<AdjustmentType, double> AdjustmentValues);
