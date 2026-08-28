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
    PortraitBlur,

    /// <summary>
    /// Controls the darkest tone level. Positive values lift the black floor (faded/matte look),
    /// negative values crush shadows deeper toward pure black. Standard [-100, 100] range.
    /// </summary>
    BlackPoint,

    /// <summary>
    /// Horizontal center of the portrait blur focus point. Range [0, 100] where 50 = center.
    /// </summary>
    BlurCenterX,

    /// <summary>
    /// Vertical center of the portrait blur focus point. Range [0, 100] where 50 = center.
    /// </summary>
    BlurCenterY,

    /// <summary>
    /// Brightens dark areas, recovers highlights, and adds contrast to reveal hidden detail.
    /// Color-neutral (no saturation change). Standard [-100, 100] range.
    /// </summary>
    Brilliance,

    /// <summary>
    /// Intelligent saturation that boosts muted colors more than already-saturated ones.
    /// Standard [-100, 100] range.
    /// </summary>
    Vibrance,

    /// <summary>
    /// Sharpens edges and adds local contrast to create depth — less grainy than Sharpening.
    /// Standard [-100, 100] range.
    /// </summary>
    Definition,

    /// <summary>
    /// Reduces pixel noise/grain. Positive values smooth grain, negative values are unused.
    /// Range [0, 100].
    /// </summary>
    NoiseReduction
}
