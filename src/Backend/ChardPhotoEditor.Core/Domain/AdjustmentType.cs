namespace ChardPhotoEditor.Core.Domain;

/// <summary>
/// The set of supported photo adjustment types.
/// Per business-rules.md BR1: every type shares the range [-100, 100], default 0.
/// </summary>
public enum AdjustmentType
{
    Exposure,
    Contrast,
    Saturation,
    Brightness,
    Temperature,
    Tint,
    Highlights,
    Shadows,
    Sharpening,
    Vignette,

    // --- Scope expansion: advanced adjustments ---
    FilmGrain,
    Clarity,
    Texture,
    Dehaze,

    /// <summary>
    /// ML-based background blur (BR13). Range is [0, 100] rather than the standard
    /// [-100, 100] used by all other adjustment types — see AdjustmentMath.RangeFor.
    /// </summary>
    PortraitBlur
}
