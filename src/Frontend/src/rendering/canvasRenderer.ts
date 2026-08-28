import type { EditState, AdjustmentType } from '../types/domain';
import { computeEffectiveAdjustments } from '../types/domain';

/**
 * Client-side Canvas preview renderer. Independently implements the same edit-instruction
 * pipeline as the backend's SkiaSharp renderer (per approved decision: independent
 * implementations, shared JSON contract, no shared code).
 *
 * Pipeline order (BR2.1 / BR13.4): Rotate/Flip -> Crop -> Color/Tone Adjustments.
 * Note: PortraitBlur is NOT rendered client-side (requires ML inference available only
 * on the server) — the preview shows all other 14 adjustments; PortraitBlur is only
 * visible in the final server-side export.
 *
 * Per approved change: manual Adjustments are never mutated by a preset. If a preset is
 * applied, its values are blended in at presetIntensity% ONLY for this preview render —
 * pass the applied preset's adjustment map via `presetAdjustmentValues`.
 */
export function renderPreview(
  canvas: HTMLCanvasElement,
  originalImage: HTMLImageElement,
  editState: EditState,
  presetAdjustmentValues: Partial<Record<AdjustmentType, number>> | null = null,
  realImageWidth?: number,
  _realImageHeight?: number,
  fastPreview: boolean = false
): void {
  const ctx = canvas.getContext('2d');
  if (!ctx) return;

  const effectiveAdjustments = computeEffectiveAdjustments(
    editState.adjustments, presetAdjustmentValues, editState.presetIntensity
  );

  // Limit preview resolution to keep per-pixel effects interactive.
  // The full-res original is only used for server-side export.
  const MAX_PREVIEW_DIM = 1200;
  const scale = Math.min(1, MAX_PREVIEW_DIM / Math.max(originalImage.width, originalImage.height));
  const previewW = Math.round(originalImage.width * scale);
  const previewH = Math.round(originalImage.height * scale);

  // (1) Rotate/Flip
  const { width: rotW, height: rotH } = getRotatedDimensions(
    previewW, previewH, editState.rotation
  );

  const offscreen = document.createElement('canvas');
  offscreen.width = rotW;
  offscreen.height = rotH;
  const offCtx = offscreen.getContext('2d')!;

  // For exact 90° increments, use explicit transform matrices to avoid floating-point
  // precision issues that cause the image to be drawn outside the canvas bounds (black).
  const normalized = ((editState.rotation % 360) + 360) % 360;

  if (normalized === 0) {
    if (editState.flipHorizontal) { offCtx.translate(rotW, 0); offCtx.scale(-1, 1); }
    if (editState.flipVertical) { offCtx.translate(0, rotH); offCtx.scale(1, -1); }
    offCtx.drawImage(originalImage, 0, 0, previewW, previewH);
  } else if (normalized === 90) {
    offCtx.translate(rotW, 0);
    offCtx.rotate(Math.PI / 2);
    if (editState.flipHorizontal) { offCtx.translate(previewW, 0); offCtx.scale(-1, 1); }
    if (editState.flipVertical) { offCtx.translate(0, previewH); offCtx.scale(1, -1); }
    offCtx.drawImage(originalImage, 0, 0, previewW, previewH);
  } else if (normalized === 180) {
    offCtx.translate(rotW, rotH);
    offCtx.rotate(Math.PI);
    if (editState.flipHorizontal) { offCtx.translate(previewW, 0); offCtx.scale(-1, 1); }
    if (editState.flipVertical) { offCtx.translate(0, previewH); offCtx.scale(1, -1); }
    offCtx.drawImage(originalImage, 0, 0, previewW, previewH);
  } else if (normalized === 270) {
    offCtx.translate(0, rotH);
    offCtx.rotate(-Math.PI / 2);
    if (editState.flipHorizontal) { offCtx.translate(previewW, 0); offCtx.scale(-1, 1); }
    if (editState.flipVertical) { offCtx.translate(0, previewH); offCtx.scale(1, -1); }
    offCtx.drawImage(originalImage, 0, 0, previewW, previewH);
  } else {
    // Free rotation (non-90° increment) — general approach
    offCtx.translate(rotW / 2, rotH / 2);
    offCtx.rotate((editState.rotation * Math.PI) / 180);
    if (editState.flipHorizontal) offCtx.scale(-1, 1);
    if (editState.flipVertical) offCtx.scale(1, -1);
    offCtx.drawImage(originalImage, -previewW / 2, -previewH / 2, previewW, previewH);
  }

  // (2) Crop — coordinates are in the real image's space, need to scale to thumbnail space
  const crop = editState.crop;
  const imgW = originalImage.naturalWidth || originalImage.width;
  const realW = realImageWidth || imgW;
  const cropScale = rotW / realW; // scale from real-image coords to thumbnail coords

  const srcX = crop ? Math.round(crop.x * cropScale) : 0;
  const srcY = crop ? Math.round(crop.y * cropScale) : 0;
  const srcW = crop ? Math.round(crop.width * cropScale) : rotW;
  const srcH = crop ? Math.round(crop.height * cropScale) : rotH;

  canvas.width = srcW;
  canvas.height = srcH;

  ctx.drawImage(offscreen, srcX, srcY, srcW, srcH, 0, 0, srcW, srcH);

  // (3) Color/Tone adjustments (per-pixel color matrix + tonal + detail/grain/vignette effects)
  const imageData = ctx.getImageData(0, 0, srcW, srcH);
  applyColorAdjustments(imageData, effectiveAdjustments);
  if (!fastPreview) {
    applyPortraitBlur(imageData, effectiveAdjustments, srcW, srcH);
    applyClarityAndTexture(imageData, effectiveAdjustments);
    applySharpening(imageData, effectiveAdjustments);
    applyDefinition(imageData, effectiveAdjustments);
    applyNoiseReduction(imageData, effectiveAdjustments);
    applyVignette(imageData, effectiveAdjustments);
    applyFilmGrain(imageData, effectiveAdjustments);
  }
  ctx.putImageData(imageData, 0, 0);
}

function getRotatedDimensions(w: number, h: number, angleDeg: number): { width: number; height: number } {
  // For exact 90° increments (the common case), swap dimensions exactly to avoid
  // floating-point rounding issues that cause off-by-one canvas sizes and black borders.
  const normalized = ((angleDeg % 360) + 360) % 360;
  if (normalized === 90 || normalized === 270) {
    return { width: h, height: w };
  }
  if (normalized === 0 || normalized === 180) {
    return { width: w, height: h };
  }
  // Free rotation: compute bounding box
  const rad = Math.abs((angleDeg * Math.PI) / 180);
  const cos = Math.cos(rad);
  const sin = Math.sin(rad);
  return {
    width: Math.ceil(w * cos + h * sin),
    height: Math.ceil(w * sin + h * cos),
  };
}

/**
 * Applies the "flat" per-pixel color adjustments: Exposure, Contrast, Dehaze, Brightness,
 * Saturation, Temperature, Tint, Highlights, Shadows. These don't need neighboring-pixel
 * information, so they're combined in a single fast pass.
 */
export function applyColorAdjustments(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const data = imageData.data;

  const brightness = (adjustments.Brightness / 100) * 0.5;
  const contrast = 1 + adjustments.Contrast / 100;
  const exposure = Math.pow(2, adjustments.Exposure / 100);
  const saturation = 1 + adjustments.Saturation / 100;
  const temperature = (adjustments.Temperature / 100) * 0.3;
  const tint = (adjustments.Tint / 100) * 0.3;
  const dehaze = adjustments.Dehaze / 100;
  const dehazeContrast = 1 + dehaze * 0.4;
  const highlights = adjustments.Highlights / 100; // -1..1
  const shadows = adjustments.Shadows / 100; // -1..1

  // Hoisted out of the pixel loop (was being recomputed millions of times).
  const brilliance = (adjustments.Brilliance ?? 0) / 100;
  const vibrance = (adjustments.Vibrance ?? 0) / 100;
  const bp = (adjustments.BlackPoint ?? 0) / 100;
  // Black Point as a levels operation (matches iPhone: increase => deeper blacks).
  const bpCrushLevel = bp > 0 ? bp * 0.3 : 0;   // remaps low end to pure black
  const bpCrushScale = bp > 0 ? 1 / (1 - bpCrushLevel) : 1;
  const bpLift = bp < 0 ? -bp * 0.25 : 0;        // softens blacks toward charcoal

  const rW = 0.3086, gW = 0.6094, bW = 0.082;

  for (let i = 0; i < data.length; i += 4) {
    let r = data[i] / 255;
    let g = data[i + 1] / 255;
    let b = data[i + 2] / 255;

    // Exposure
    r *= exposure; g *= exposure; b *= exposure;

    // Contrast
    r = (r - 0.5) * contrast + 0.5;
    g = (g - 0.5) * contrast + 0.5;
    b = (b - 0.5) * contrast + 0.5;

    // Dehaze (as contrast boost)
    r = (r - 0.5) * dehazeContrast + 0.5;
    g = (g - 0.5) * dehazeContrast + 0.5;
    b = (b - 0.5) * dehazeContrast + 0.5;

    // Brightness
    r += brightness; g += brightness; b += brightness;

    // Highlights/Shadows: iPhone-style tonal targeting.
    // Highlights targets only bright pixels (luma > 0.5) with a smooth power curve.
    // Negative = recover/darken brights, Positive = push brights further.
    // Shadows targets only dark pixels (luma < 0.5).
    // Negative = crush darks deeper, Positive = lift/reveal shadow detail.
    const luma = rW * r + gW * g + bW * b;
    if (highlights !== 0) {
      // Quadratic curve: only pixels above 0.5 are affected, effect intensifies toward pure white
      const t = Math.max(0, luma - 0.5) * 2; // 0 at luma=0.5, 1 at luma=1.0
      const weight = t * t; // quadratic — strongly targets the brightest pixels
      const delta = highlights * weight;
      r += delta; g += delta; b += delta;
    }
    if (shadows !== 0) {
      // Quadratic curve: only pixels below 0.5 are affected, effect intensifies toward pure black
      const t = Math.max(0, 0.5 - luma) * 2; // 0 at luma=0.5, 1 at luma=0
      const weight = t * t; // quadratic — strongly targets the darkest pixels
      const delta = shadows * weight;
      r += delta; g += delta; b += delta;
    }

    // Saturation
    const gray = rW * r + gW * g + bW * b;
    r = gray + saturation * (r - gray);
    g = gray + saturation * (g - gray);
    b = gray + saturation * (b - gray);

    // Temperature (warm/cool) and Tint (magenta/green)
    r += temperature;
    b -= temperature;
    r += tint * 0.5;
    g -= tint;
    b += tint * 0.5;

    // BlackPoint: lifts or lowers the black floor.
    // Black Point: a levels operation, not a flat offset.
    // Positive => remaps the low end to pure black (deeper blacks), matching iPhone.
    // Negative => lifts the floor so shadows read as charcoal instead of black.
    if (bpCrushLevel > 0) {
      r = (r - bpCrushLevel) * bpCrushScale;
      g = (g - bpCrushLevel) * bpCrushScale;
      b = (b - bpCrushLevel) * bpCrushScale;
    } else if (bpLift > 0) {
      r = bpLift + r * (1 - bpLift);
      g = bpLift + g * (1 - bpLift);
      b = bpLift + b * (1 - bpLift);
    }

    // Brilliance: brightens darks, eases highlights, adds contrast — colour neutral.
    if (brilliance !== 0) {
      const lumaB = rW * r + gW * g + bW * b;
      const lift = Math.max(0, 0.5 - lumaB) * brilliance * 0.6;
      const compress = Math.max(0, lumaB - 0.5) * brilliance * -0.2;
      r += lift + compress; g += lift + compress; b += lift + compress;
    }

    // Vibrance: boosts muted colours more than already-saturated ones.
    // The 0.7 ceiling means -100 yields muted tones, never full black and white
    // (Saturation is the control that reaches greyscale).
    if (vibrance !== 0) {
      const maxC = Math.max(r, g, b);
      const minC = Math.min(r, g, b);
      const currentSat = maxC > 0 ? (maxC - minC) / maxC : 0;
      const multiplier = 1 + vibrance * (1 - currentSat) * 0.7;
      const grayV = rW * r + gW * g + bW * b;
      r = grayV + multiplier * (r - grayV);
      g = grayV + multiplier * (g - grayV);
      b = grayV + multiplier * (b - grayV);
    }

    data[i] = clampByte(r * 255);
    data[i + 1] = clampByte(g * 255);
    data[i + 2] = clampByte(b * 255);
  }
}

/**
 * Clarity/Texture: local-contrast/fine-detail enhancement via unsharp-mask technique
 * (blur a copy, blend the original+blurred difference back in), matching the backend's
 * SkiaSharp ApplyClarityAndTexture approach.
 */
export function applyClarityAndTexture(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const clarity = adjustments.Clarity;
  const texture = adjustments.Texture;
  if (clarity === 0 && texture === 0) return;

  const strength = (clarity + texture) / 200; // normalize [-200,200] -> [-1,1]
  const { width, height, data } = imageData;
  const blurred = boxBlur(data, width, height, 4);

  for (let i = 0; i < data.length; i += 4) {
    for (let c = 0; c < 3; c++) {
      const orig = data[i + c];
      const blur = blurred[i + c];
      const diff = orig - blur;
      data[i + c] = clampByte(orig + diff * strength);
    }
  }
}

/** Sharpening: unsharp mask with a smaller blur radius than Clarity/Texture (finer edge emphasis). */
export function applySharpening(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const sharpening = adjustments.Sharpening;
  if (sharpening === 0) return;

  const strength = sharpening / 100; // -1..1
  const { width, height, data } = imageData;
  const blurred = boxBlur(data, width, height, 1);

  for (let i = 0; i < data.length; i += 4) {
    for (let c = 0; c < 3; c++) {
      const orig = data[i + c];
      const blur = blurred[i + c];
      const diff = orig - blur;
      data[i + c] = clampByte(orig + diff * strength);
    }
  }
}

/** Simple box blur used as the basis for the unsharp-mask effects above. */
function boxBlur(data: Uint8ClampedArray, width: number, height: number, radius: number): Uint8ClampedArray {
  const out = new Uint8ClampedArray(data.length);

  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      let r = 0, g = 0, b = 0, count = 0;
      for (let dy = -radius; dy <= radius; dy++) {
        const ny = y + dy;
        if (ny < 0 || ny >= height) continue;
        for (let dx = -radius; dx <= radius; dx++) {
          const nx = x + dx;
          if (nx < 0 || nx >= width) continue;
          const idx = (ny * width + nx) * 4;
          r += data[idx]; g += data[idx + 1]; b += data[idx + 2];
          count++;
        }
      }
      const outIdx = (y * width + x) * 4;
      out[outIdx] = r / count;
      out[outIdx + 1] = g / count;
      out[outIdx + 2] = b / count;
      out[outIdx + 3] = data[outIdx + 3];
    }
  }
  return out;
}

/** Vignette: darkens pixels based on distance from image center. */
export function applyVignette(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const vignette = adjustments.Vignette;
  if (vignette === 0) return;

  const { width, height, data } = imageData;
  const cx = width / 2, cy = height / 2;
  const maxDist = Math.sqrt(cx * cx + cy * cy);
  const strength = vignette / 100; // -1..1, positive = darken edges, negative = lighten edges

  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const dx = x - cx, dy = y - cy;
      const dist = Math.sqrt(dx * dx + dy * dy) / maxDist; // 0 at center, 1 at corner
      const falloff = Math.pow(dist, 2); // quadratic falloff
      const factor = 1 - strength * falloff * 0.7;

      const idx = (y * width + x) * 4;
      data[idx] = clampByte(data[idx] * factor);
      data[idx + 1] = clampByte(data[idx + 1] * factor);
      data[idx + 2] = clampByte(data[idx + 2] * factor);
    }
  }
}

/**
 * Film Grain: per-pixel noise overlay. Uses a deterministic seeded PRNG (based on image
 * dimensions) so the same edit state always renders the same grain pattern in preview,
 * mirroring the backend's deterministic approach (BR11.2) as closely as practical for a
 * live preview (not required to match the server's exact grain pixel-for-pixel, since the
 * server render is authoritative — this just needs to look representative).
 */
export function applyFilmGrain(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const grain = adjustments.FilmGrain;
  if (grain === 0) return;

  const { width, height, data } = imageData;
  const intensity = (Math.abs(grain) / 100) * 40;
  let seed = width * 397 + height;
  const rand = () => {
    seed = (seed * 9301 + 49297) % 233280;
    return seed / 233280;
  };

  for (let i = 0; i < data.length; i += 4) {
    const noise = (rand() * 2 - 1) * intensity;
    data[i] = clampByte(data[i] + noise);
    data[i + 1] = clampByte(data[i + 1] + noise);
    data[i + 2] = clampByte(data[i + 2] + noise);
  }
}

/**
 * Definition: builds local contrast and depth around edges.
 * Uses a wider radius than Sharpening so it shapes structure rather than
 * amplifying pixel-level noise — matches Apple's "less grainy than Sharpness".
 */
function applyDefinition(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const definition = adjustments.Definition ?? 0;
  if (definition === 0) return;

  const strength = definition / 100;
  const { width, height, data } = imageData;
  const blurred = boxBlur(data, width, height, 3);

  for (let i = 0; i < data.length; i += 4) {
    for (let c = 0; c < 3; c++) {
      const orig = data[i + c];
      const blur = blurred[i + c];
      const diff = orig - blur;
      data[i + c] = clampByte(orig + diff * strength);
    }
  }
}

/**
 * Noise Reduction: simple box-blur smoothing pass. Higher values = smoother but softer image.
 */
function applyNoiseReduction(imageData: ImageData, adjustments: Record<AdjustmentType, number>): void {
  const nr = adjustments.NoiseReduction ?? 0;
  if (nr <= 0) return;

  const strength = nr / 100;
  const radius = Math.max(1, Math.round(strength * 3));
  const { width, height, data } = imageData;
  const blurred = boxBlur(data, width, height, radius);

  // Blend original with blurred based on strength
  for (let i = 0; i < data.length; i += 4) {
    for (let c = 0; c < 3; c++) {
      data[i + c] = clampByte(data[i + c] + (blurred[i + c] - data[i + c]) * strength);
    }
  }
}

/**
 * Center-focus radial depth blur — simulates shallow DOF without ML.
 * Center ~40% stays sharp, edges get progressively blurred.
 */
function applyPortraitBlur(imageData: ImageData, adjustments: Record<AdjustmentType, number>, width: number, height: number): void {
  const blur = adjustments.PortraitBlur ?? 0;
  if (blur <= 0) return;

  const strength = blur / 100;
  // Focus center from adjustments (0-100 percentage → pixel coords)
  const centerXPct = (adjustments.BlurCenterX ?? 50) / 100;
  const centerYPct = (adjustments.BlurCenterY ?? 50) / 100;
  const cx = width * centerXPct;
  const cy = height * centerYPct;
  const maxDist = Math.sqrt(Math.max(cx, width - cx) ** 2 + Math.max(cy, height - cy) ** 2);
  const { data } = imageData;

  // Create blurred copy using box blur (radius proportional to strength)
  const radius = Math.max(2, Math.round(strength * 6));
  const blurred = boxBlur(data, width, height, radius);

  // Blend: center stays sharp, edges get blurred
  for (let y = 0; y < height; y++) {
    const dy = y - cy;
    for (let x = 0; x < width; x++) {
      const dx = x - cx;
      const dist = Math.sqrt(dx * dx + dy * dy) / maxDist;
      const blurAmount = Math.min(1, Math.max(0, (dist - 0.25) / 0.35));

      if (blurAmount > 0) {
        const i = (y * width + x) * 4;
        data[i] = data[i] + (blurred[i] - data[i]) * blurAmount;
        data[i + 1] = data[i + 1] + (blurred[i + 1] - data[i + 1]) * blurAmount;
        data[i + 2] = data[i + 2] + (blurred[i + 2] - data[i + 2]) * blurAmount;
      }
    }
  }
}

function clampByte(v: number): number {
  return Math.max(0, Math.min(255, v)) | 0;
}

/** Clamp utility matching backend AdjustmentMath.Clamp */
export function clampAdjustment(type: AdjustmentType, value: number): number {
  const min = type === 'PortraitBlur' ? 0 : -100;
  const max = 100;
  return Math.max(min, Math.min(max, value));
}
