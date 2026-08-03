import { describe, expect, it } from 'vitest';
import fc from 'fast-check';
import contract from '../../../Shared/preset-render-contract.json';
import {
  applyColorAdjustments,
  applyFilmGrain,
  applySharpening,
  applyVignette,
} from './canvasRenderer';
import {
  computeEffectiveAdjustments,
  defaultAdjustments,
  type AdjustmentType,
} from '../types/domain';

fc.configureGlobal({ numRuns: 100, seed: 424242 });

function imageData(width: number, height: number, rgb: number[]): ImageData {
  const data = new Uint8ClampedArray(width * height * 4);
  for (let pixel = 0; pixel < width * height; pixel++) {
    data[pixel * 4] = rgb[pixel * 3];
    data[pixel * 4 + 1] = rgb[pixel * 3 + 1];
    data[pixel * 4 + 2] = rgb[pixel * 3 + 2];
    data[pixel * 4 + 3] = 255;
  }
  return { width, height, data } as unknown as ImageData;
}

function adjustments(overrides: Partial<Record<AdjustmentType, number>> = {}) {
  return { ...defaultAdjustments(), ...overrides };
}

describe('shared preset render contract', () => {
  for (const vector of contract.colorCases) {
    it(vector.name, () => {
      const target = imageData(1, 1, vector.inputRgb);
      applyColorAdjustments(
        target,
        adjustments(vector.adjustments as Partial<Record<AdjustmentType, number>>),
      );

      vector.expectedRgb.forEach((expected, channel) => {
        expect(Math.abs(target.data[channel] - expected)).toBeLessThanOrEqual(contract.channelTolerance);
      });
    });
  }

  it('darkens vignette corners more than the center', () => {
    const target = imageData(5, 5, Array(25).fill([180, 180, 180]).flat());
    applyVignette(target, adjustments({ Vignette: 50 }));
    const corner = target.data[0];
    const center = target.data[(2 * 5 + 2) * 4];
    expect(corner).toBeLessThan(center);
  });

  it('does not reduce step-edge contrast when sharpening is positive', () => {
    const target = imageData(5, 1, [40, 40, 40, 40, 40, 40, 40, 40, 40, 200, 200, 200, 200, 200, 200]);
    const before = target.data[3 * 4] - target.data[2 * 4];
    applySharpening(target, adjustments({ Sharpening: 50 }));
    const after = target.data[3 * 4] - target.data[2 * 4];
    expect(after).toBeGreaterThanOrEqual(before);
  });

  it('renders deterministic film grain for identical dimensions and pixels', () => {
    const pixels = Array(16).fill([128, 128, 128]).flat();
    const first = imageData(4, 4, pixels);
    const second = imageData(4, 4, pixels);
    applyFilmGrain(first, adjustments({ FilmGrain: 30 }));
    applyFilmGrain(second, adjustments({ FilmGrain: 30 }));
    expect([...first.data]).toEqual([...second.data]);
  });
});

describe('non-destructive preset intensity properties', () => {
  it('keeps every blended value between manual and preset endpoints', () => {
    fc.assert(fc.property(
      fc.integer({ min: -100, max: 100 }),
      fc.integer({ min: -100, max: 100 }),
      fc.integer({ min: 0, max: 100 }),
      (manualValue, presetValue, intensity) => {
        const manual = adjustments({ Exposure: manualValue });
        const result = computeEffectiveAdjustments(manual, { Exposure: presetValue }, intensity);
        expect(result.Exposure).toBeGreaterThanOrEqual(Math.min(manualValue, presetValue));
        expect(result.Exposure).toBeLessThanOrEqual(Math.max(manualValue, presetValue));
      },
    ));
  });

  it('preserves manual input and exact zero/full intensity endpoints', () => {
    fc.assert(fc.property(
      fc.integer({ min: -100, max: 100 }),
      fc.integer({ min: -100, max: 100 }),
      (manualValue, presetValue) => {
        const manual = adjustments({ Contrast: manualValue, Saturation: 17 });
        const snapshot = { ...manual };
        const zero = computeEffectiveAdjustments(manual, { Contrast: presetValue }, 0);
        const full = computeEffectiveAdjustments(manual, { Contrast: presetValue }, 100);

        expect(zero.Contrast).toBe(manualValue);
        expect(full.Contrast).toBe(presetValue);
        expect(full.Saturation).toBe(17);
        expect(manual).toEqual(snapshot);
      },
    ));
  });
});
