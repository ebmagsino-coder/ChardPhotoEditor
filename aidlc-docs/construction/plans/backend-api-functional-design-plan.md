# Functional Design Plan — Backend API Unit

**Input**: `unit-of-work.md`, `unit-of-work-story-map.md`, `application-design/*`, `requirements.md`, `stories.md`

## Unit Context

Backend API owns all 4 components (Identity, PhotoLibrary, EditEngine, RenderExport) and 2 services (IdentityService, PhotoEditingService), covering all 22 stories (full coverage on backend per story map). This stage defines the technology-agnostic business logic: domain entities, business rules, validation, and (per PBT extension) testable properties — before NFR/Infrastructure/Code Generation stages introduce ASP.NET Core/MSSQL specifics.

## Execution Checklist

- [x] Step 1: Resolve adjustment value model questions (see Questions 1-3) — RESULT: -100..100 range, default 0, clamp silently on out-of-range
- [x] Step 2: Resolve edit pipeline ordering and crop validation questions (see Questions 4-5 + Clarification 1) — RESULT: rotate/flip -> crop -> adjustments; crop must exactly match active aspect ratio (0% tolerance)
- [x] Step 3: Resolve preset partial-overwrite exact algorithm (see Question 6) — RESULT: sentinel/null-based per-adjustment map
- [x] Step 4: Resolve undo/redo history data model question (see Question 7) — RESULT: delta/diff-based history entries
- [x] Step 5: Resolve upload/file validation limits (see Question 8 + Clarification 2) — RESULT: max 25MB, max 8000x8000px (SECURITY-05 compliant)
- [x] Step 6: Resolve auth/session policy specifics (see Question 9 + Clarification 3) — RESULT: 7-day inactivity session expiration, 5-attempts/15-min lockout (SECURITY-12 compliant)
- [x] Step 7: Identify testable properties per PBT-01 (round-trip, invariant, idempotence categories) — 12 properties identified, see business-logic-model.md
- [x] Step 8: Generate `business-logic-model.md`
- [x] Step 9: Generate `business-rules.md`
- [x] Step 10: Generate `domain-entities.md`
- [x] Step 11: Present for review and approval — APPROVED by user

## Finalized Decisions

- **Adjustment model**: All 10 adjustment types (Exposure, Contrast, Saturation, Brightness, Temperature, Tint, Highlights, Shadows, Sharpening, Vignette) use a uniform range of -100 to +100, default 0. Out-of-range client input is silently clamped to the nearest bound.
- **Edit pipeline order**: Rotate/flip is applied first, then crop (crop coordinates are relative to the rotated/flipped image), then color adjustments last. This order applies identically in both the client-side preview renderer and the server-side final renderer.
- **Crop validation**: Crop region must be fully within image bounds, minimum size 10x10 px. When an aspect ratio is active, the crop box's actual ratio must exactly match the target ratio (0% tolerance) — enforced by locking resize handles in the UI so free-form deviation is not possible; the backend also validates the ratio exactly.
- **Preset data model**: Each preset stores a map of `AdjustmentType -> value | null`. A `null` (or absent key) means "this preset does not touch this adjustment." Applying a preset iterates its map: for keys with non-null values, overwrite the current adjustment; for null/absent keys, leave the current value untouched.
- **Undo/redo history**: Delta-based. Each history entry records only the specific change (e.g., `{ type: "AdjustmentChanged", adjustmentType: "Exposure", oldValue: 10, newValue: 20 }` or `{ type: "CropChanged", oldRegion: {...}, newRegion: {...} }` or `{ type: "PresetApplied", presetId, changedAdjustments: {...} }`). Current state is reconstructed by replaying all deltas from the original state. Undo replays back one entry; redo replays forward one entry.
- **Upload limits**: Max file size 25 MB, max dimension 8000x8000 pixels — satisfies SECURITY-05 (mandatory size bounds) while remaining generous enough for typical high-res phone/camera photos.
- **Session/auth policy**: Sessions expire after 7 days of inactivity (not on a fixed timer — sliding expiration refreshed on activity), invalidated immediately on explicit logout. Login lockout after 5 failed attempts within a 15-minute window, locked for 15 minutes — satisfies SECURITY-12.
- **No security exceptions needed** — all conflicts were resolved by complying with the Security Baseline extension rather than requesting a documented override.

---

## Clarifying Questions

### Question 1: Adjustment Value Range
What numeric range should each adjustment slider (exposure, contrast, saturation, brightness, temperature, tint, highlights, shadows, sharpening, vignette) use?

A) Uniform range for all: -100 to +100, default 0 (Lightroom-like convention)
B) Uniform range for all: -1.0 to +1.0 (normalized float), default 0.0
C) Different ranges per adjustment type (e.g., temperature in Kelvin-like range, others in -100..100) — requires per-adjustment specification
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 2: Adjustment Default Value
Is the default (reset) value for every adjustment always the numeric zero/midpoint of its range, or do any adjustments have a non-zero default?

A) Yes, all adjustments default to 0 (or range midpoint) — simple and consistent
B) Some adjustments have non-zero defaults (please specify which and what value after [Answer]: tag)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 3: Out-of-Range Adjustment Requests
If a client sends an adjustment value outside the valid range (e.g., exposure = 500), what should the backend do?

A) Clamp silently to the nearest valid bound and proceed
B) Reject the request with a validation error (HTTP 400), no clamping
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 4: Edit Pipeline Order of Operations
When rendering (both client preview and server final render), in what order should crop, rotation, flip, and adjustments be applied to the original image?

A) Rotate/flip first, then crop (crop coordinates are relative to the rotated/flipped image), then color adjustments last
B) Crop first (relative to original orientation), then rotate/flip, then color adjustments
C) Other order (please describe after [Answer]: tag below)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 5: Crop Region Validation
What validation rules should apply to a crop region?

A) Crop region must be fully within the image bounds, minimum size of e.g. 10x10 pixels, no other constraints
B) Crop region must be fully within image bounds AND respect the currently selected aspect ratio (if one is active) within a small tolerance
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 6: Preset Partial-Overwrite — Precise Algorithm
Per the approved decision, applying a preset only changes adjustments the preset "explicitly defines." How is "explicitly defines" determined at the data level?

A) A preset record stores a value for every adjustment it wants to set (e.g., a dictionary/map of adjustmentType -> value); any adjustment NOT present as a key in that map is left untouched. Presets can define anywhere from 1 to all adjustment types.
B) A preset record always stores a value for every adjustment type, but uses a special "no-op" sentinel value (e.g., null) for adjustments it doesn't want to touch, alongside real values for ones it does.
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 7: Undo/Redo History Data Model
How should the persistent undo/redo history be modeled at the business logic level?

A) Store a full snapshot of the entire EditState (crop + rotation + flip + all adjustments) at each history entry — simple to reason about and implement, but larger storage footprint
B) Store only the delta/diff of what changed at each history entry (e.g., "exposure changed from 10 to 20"), requiring replay from the original to reconstruct any given state — smaller storage, more complex logic
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 8: Upload File Size and Dimension Limits
What are the specific limits for photo uploads?

A) Max file size 25 MB, max dimension 8000x8000 pixels (generous, covers typical high-res phone/camera photos)
B) Max file size 10 MB, max dimension 4000x4000 pixels (more conservative, sufficient for casual/hobbyist use per requirements)
C) No hard limit needed given personal scale — rely only on reasonable server memory/timeout limits
X) Other (please describe after [Answer]: tag below)

[Answer]: C

### Question 9: Session/Token Expiration and Lockout Policy
What specific session expiration and brute-force lockout policy should apply (required by SECURITY-12)?

A) Session expires after 24 hours of inactivity; login lockout after 5 failed attempts within 15 minutes, locked for 15 minutes
B) Session expires after 7 days (persistent "remember me" style, appropriate for a personal-scale single-user-ish app); login lockout after 5 failed attempts within 15 minutes, locked for 15 minutes
X) Other (please describe after [Answer]: tag below)

[Answer]: X. No expiration unless logout. No login lockout also.
