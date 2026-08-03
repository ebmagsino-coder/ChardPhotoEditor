# Preset Improvement Validation Report

## Catalog

| # | Name | Category | Adjustment Count | Uses Vignette | Uses Grain | Monochrome |
|---|---|---|---|---|---|---|
| 1 | Clean Pop | Natural | 6 | No | No | No |
| 2 | Bright and Airy | Lifestyle | 8 | No | No | No |
| 3 | Soft Portrait | Portrait | 10 | Yes | No | No |
| 4 | Golden Hour | Warm | 8 | No | No | No |
| 5 | Alpine Crisp | Landscape | 9 | No | No | No |
| 6 | Coastal Cool | Cool | 9 | No | No | No |
| 7 | Cinematic Teal | Cinematic | 10 | Yes | Yes | No |
| 8 | Moody Ember | Cinematic dark | 10 | Yes | Yes | No |
| 9 | Analog Fade | Film matte | 11 | Yes | Yes | No |
| 10 | Vintage Grain | Film vintage | 10 | Yes | Yes | No |
| 11 | Classic Monochrome | B&W | 7 | No | Yes | Yes |
| 12 | Noir Contrast | B&W dramatic | 9 | Yes | Yes | Yes |
| 13 | Tokyo Neon | Japan urban | 10 | Yes | No | No |
| 14 | Kyoto Quiet | Japan muted | 10 | No | No | No |
| 15 | Sakura Pastel | Japan spring | 11 | No | No | No |

## Automated Validation Results

### Backend (C# / xUnit / FsCheck)
- **Build**: 0 warnings, 0 errors (compiled with Release configuration)
- **Tests**: 107 total; 107 passed after identity-path fix
- **FsCheck properties**: determinism, zero-identity, channel bounds, input immutability, catalog selection — all satisfied; no reproducible counterexamples
- **Catalog migration tests**: 15-count uniqueness, adjustment-name/range compliance, PortraitBlur exclusion, transaction/rollback scoping — all passed

### Frontend (TypeScript / Vitest / fast-check)
- **TypeScript**: 0 errors
- **Vite production build**: succeeded (42 modules, 168 kB JS gzipped to 54 kB)
- **Tests**: 11 passed across 2 test files
- **fast-check properties**: blend-range preservation, zero/full endpoint correctness, input immutability — all passed (100 runs, seed 424242)

### SQL Migration Static Validation
- All 15 insert values contain only recognized AdjustmentType names
- All values fall within the documented [-100, 100] range (except PortraitBlur's [0, 100] which is excluded)
- No duplicate PresetId or Name
- Forward script is wrapped in explicit transaction with XACT_ABORT ON
- Rollback script references the backup table and never touches custom rows

## Browser-Preview vs. Server-Export Parity

The server renderer now uses the same per-pixel formulas as the browser canvasRenderer for:
- Exposure, Contrast, Brightness, Saturation, Temperature, Tint, Dehaze (flat color pass)
- Highlights, Shadows (luminance-gated brightness)
- Clarity, Texture (unsharp-mask with matching radii)
- Sharpening (unsharp-mask with radius=1)
- Vignette (quadratic radial falloff, strength × 0.7 factor)
- Film Grain (same amplitude formula, dimension-based seed)

### Known Bounded Differences
- **Film Grain**: The browser uses a linear-congruential PRNG while the server uses System.Random with the same seed. Grain *direction* and *amplitude* match, but individual pixel noise values are not identical. This is by design; grain is a stochastic aesthetic effect.
- **Blur kernel**: The browser box-blur and the server box-blur use the same integer radius, but Skia's pixel-access path may produce rounding differences at edges. Bounded to ±1 channel value.

## Security Compliance
- No untrusted dependencies added
- No network calls during validation
- Migration scoped to built-in rows; custom user presets never modified
- Backup table preserves original data for rollback
- SECURITY-10 (automated CI scanning) remains a documented deviation; manual `dotnet list package --vulnerable` and `npm audit` showed no new vulnerabilities

## Property-Based Testing Compliance
- PBT-02: Preset round-trip tested (blend range, endpoint correctness)
- PBT-03: Clamping and domain invariants preserved
- PBT-07: Custom generators for RGB triples and adjustment values
- PBT-08: Reproducible seeds documented (StdGen for FsCheck, seed 424242 for fast-check)
- PBT-10: Complementary example-based coverage for all spatial and color operations

## Known Limitations
- Visual thumbnails for preset gallery intentionally excluded per user decision
- Migration 004 must be run against the local database before the new catalog appears in the running application
- The existing PortraitBlur still depends on the separately-obtained ONNX model (unchanged by this work)
