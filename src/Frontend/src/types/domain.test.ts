import { describe, it, expect } from 'vitest';
import {
  computeEffectiveAdjustments,
  defaultAdjustments,
  type AdjustmentType,
} from './domain';

// Small helper: start from real defaults, then override just the fields a test cares about.
// Keeps each test readable and ensures every adjustment key exists (like the app does).
function withManual(overrides: Partial<Record<AdjustmentType, number>> = {}) {
  return { ...defaultAdjustments(), ...overrides };
}

describe('computeEffectiveAdjustments', () => {
  // --- The short-circuit cases: no preset should change nothing ---

  it('returns the manual values unchanged when no preset is applied', () => {
    const manual = withManual({ Contrast: 20 });
    const result = computeEffectiveAdjustments(manual, null, 100);
    // Same object is returned untouched — the fast path.
    expect(result).toBe(manual);
  });

  it('returns the manual values unchanged at intensity 0', () => {
    const manual = withManual({ Contrast: 20 });
    const result = computeEffectiveAdjustments(manual, { Contrast: 40 }, 0);
    expect(result.Contrast).toBe(20);
  });

  // --- The core rule: effect = clamp(manual + preset * intensity/100) ---

  it('stacks the full preset value on top of the manual value at intensity 100', () => {
    const manual = withManual({ Exposure: 25 });
    const result = computeEffectiveAdjustments(manual, { Exposure: 40 }, 100);
    expect(result.Exposure).toBe(65); // 25 + 40
  });

  it('scales the preset contribution by intensity', () => {
    const manual = withManual({ Exposure: 0 });
    const result = computeEffectiveAdjustments(manual, { Exposure: 80 }, 50);
    expect(result.Exposure).toBe(40); // 0 + 80 * 0.5
  });

  it('clamps the stacked result to the valid range', () => {
    const manual = withManual({ Exposure: 80 });
    const result = computeEffectiveAdjustments(manual, { Exposure: 60 }, 100);
    expect(result.Exposure).toBe(100); // 80 + 60 = 140, clamped to 100
  });

  // --- Regression guard for the "Highlights does nothing after Dramatic" bug ---

  it('keeps a manual slider responsive while a preset is applied', () => {
    const preset = { Highlights: -22 };
    const untouched = computeEffectiveAdjustments(withManual(), preset, 100);
    const nudged = computeEffectiveAdjustments(withManual({ Highlights: 30 }), preset, 100);

    expect(untouched.Highlights).toBe(-22);   // preset alone
    expect(nudged.Highlights).toBe(8);          // 30 manual + (-22) preset — slider clearly moved it
    expect(nudged.Highlights).not.toBe(untouched.Highlights);
  });

  // --- Adjustments the preset does NOT define must pass through untouched ---

  it('leaves adjustments the preset does not define at their manual value', () => {
    const manual = withManual({ Saturation: 17 });
    const result = computeEffectiveAdjustments(manual, { Contrast: 40 }, 100);
    expect(result.Saturation).toBe(17);
  });

  // --- Positional adjustments interpolate instead of summing ---

  it('interpolates the blur focus point instead of adding coordinates', () => {
    const manual = withManual({ BlurCenterX: 50 });
    const result = computeEffectiveAdjustments(manual, { BlurCenterX: 90 }, 50);
    expect(result.BlurCenterX).toBe(70); // midpoint of 50 and 90, not 50 + 45
  });

  // --- Non-destructive: the input object must never be mutated ---

  it('never mutates the manual adjustments passed in', () => {
    const manual = withManual({ Contrast: 20 });
    const snapshot = { ...manual };
    computeEffectiveAdjustments(manual, { Contrast: 40 }, 100);
    expect(manual).toEqual(snapshot);
  });
});
