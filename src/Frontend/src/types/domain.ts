/** Matches the backend's AdjustmentType enum — all 15 types */
export type AdjustmentType =
  | 'Exposure' | 'Contrast' | 'Saturation' | 'Brightness'
  | 'Temperature' | 'Tint' | 'Highlights' | 'Shadows'
  | 'Sharpening' | 'Vignette'
  | 'FilmGrain' | 'Clarity' | 'Texture' | 'Dehaze' | 'PortraitBlur';

export const ALL_ADJUSTMENT_TYPES: AdjustmentType[] = [
  'Exposure', 'Contrast', 'Saturation', 'Brightness',
  'Temperature', 'Tint', 'Highlights', 'Shadows',
  'Sharpening', 'Vignette',
  'FilmGrain', 'Clarity', 'Texture', 'Dehaze', 'PortraitBlur',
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

/** Returns the default adjustment value map (all 0) */
export function defaultAdjustments(): Record<AdjustmentType, number> {
  return Object.fromEntries(ALL_ADJUSTMENT_TYPES.map(t => [t, 0])) as Record<AdjustmentType, number>;
}

/** Returns the range for a given adjustment type */
export function adjustmentRange(type: AdjustmentType): { min: number; max: number } {
  return type === 'PortraitBlur' ? { min: 0, max: 100 } : { min: -100, max: 100 };
}

/**
 * Computes the "effective" adjustment values for preview rendering by blending manual
 * Adjustments with an applied preset's values at presetIntensity%, WITHOUT mutating the
 * manual adjustments (mirrors backend PresetBlend.ComputeEffectiveAdjustments).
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
    effective[type] = manualValue + (presetValue - manualValue) * t;
  }
  return effective;
}
