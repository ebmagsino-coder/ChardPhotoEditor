/** Matches the backend's AdjustmentType enum — all 22 types */
export type AdjustmentType =
  | 'Exposure' | 'Brilliance' | 'Highlights' | 'Shadows' | 'Contrast' | 'Brightness' | 'BlackPoint'
  | 'Saturation' | 'Vibrance' | 'Temperature' | 'Tint'
  | 'Sharpening' | 'Definition' | 'NoiseReduction' | 'Vignette'
  | 'FilmGrain' | 'Clarity' | 'Texture' | 'Dehaze'
  | 'PortraitBlur' | 'BlurCenterX' | 'BlurCenterY';

export const ALL_ADJUSTMENT_TYPES: AdjustmentType[] = [
  'Exposure', 'Brilliance', 'Highlights', 'Shadows', 'Contrast', 'Brightness', 'BlackPoint',
  'Saturation', 'Vibrance', 'Temperature', 'Tint',
  'Sharpening', 'Definition', 'NoiseReduction', 'Vignette',
  'FilmGrain', 'Clarity', 'Texture', 'Dehaze',
  'PortraitBlur', 'BlurCenterX', 'BlurCenterY',
];

export type AspectRatioLock = 'FreeForm' | 'Original' | 'Square' | 'FourThree' | 'SixteenNine';

export interface CropRegion {
  x: number;
  y: number;
  width: number;
  height: number;
  aspectRatioLock: AspectRatioLock;
}

export interface EditState {
  crop: CropRegion | null;
  rotation: number;
  flipHorizontal: boolean;
  flipVertical: boolean;
  /** Manual slider values only — applying a preset never changes these (see presetIntensity). */
  adjustments: Record<AdjustmentType, number>;
  appliedPresetId: string | null;
  /** 0-100 blend strength for the applied preset. Only meaningful when appliedPresetId is set. */
  presetIntensity: number;
}

export interface Photo {
  photoId: string;
  originalFileName: string;
  uploadedAt: string;
  currentEditState?: EditState;
}

export interface Preset {
  presetId: string;
  name: string;
  isBuiltIn: boolean;
  ownerUserId: string | null;
  adjustmentValues: Partial<Record<AdjustmentType, number>>;
}

/** Returns the default adjustment value map (all 0 except blur center which defaults to 50) */
export function defaultAdjustments(): Record<AdjustmentType, number> {
  const defaults = Object.fromEntries(ALL_ADJUSTMENT_TYPES.map(t => [t, 0])) as Record<AdjustmentType, number>;
  defaults.BlurCenterX = 50;
  defaults.BlurCenterY = 50;
  return defaults;
}

/** Returns the range for a given adjustment type */
export function adjustmentRange(type: AdjustmentType): { min: number; max: number } {
  if (type === 'PortraitBlur' || type === 'BlurCenterX' || type === 'BlurCenterY' || type === 'NoiseReduction') return { min: 0, max: 100 };
  return { min: -100, max: 100 };
}

/** Positional adjustments describe a location, so they interpolate instead of summing. */
function isPositionalAdjustment(type: AdjustmentType): boolean {
  return type === 'BlurCenterX' || type === 'BlurCenterY';
}

/**
 * Computes the "effective" adjustment values for preview rendering.
 *
 * A preset acts as a separate layer stacked on top of the manual sliders, the way a
 * filter does in the iPhone Photos app. The preset's contribution is scaled by
 * intensity/100 and added to the manual value, then clamped to the type's range:
 *
 *     effective = clamp(manual + presetValue * intensity/100)
 *
 * Manual adjustments are never mutated, a slider always responds while a preset is
 * applied, and intensity 0 collapses to exactly the manual value.
 * Mirrors backend PresetBlend.ComputeEffectiveAdjustments.
 */
export function computeEffectiveAdjustments(
  manual: Record<AdjustmentType, number>,
  presetAdjustmentValues: Partial<Record<AdjustmentType, number>> | null,
  presetIntensity: number
): Record<AdjustmentType, number> {
  if (!presetAdjustmentValues || presetIntensity <= 0) return manual;

  const t = Math.max(0, Math.min(100, presetIntensity)) / 100;
  const effective = { ...manual };
  for (const [type, presetValue] of Object.entries(presetAdjustmentValues) as [AdjustmentType, number][]) {
    const manualValue = manual[type] ?? 0;

    const blended = isPositionalAdjustment(type)
      ? manualValue + (presetValue - manualValue) * t  // coordinates interpolate
      : manualValue + presetValue * t;                 // effects stack

    const { min, max } = adjustmentRange(type);
    effective[type] = Math.max(min, Math.min(max, blended));
  }
  return effective;
}
