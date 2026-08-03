# Business Rules — Backend API

## BR1: Adjustment Value Rules
- BR1.1 Every adjustment type has range [-100, 100], default 0.
- BR1.2 Any incoming adjustment value outside [-100, 100] is clamped to the nearest bound (`clamp(value, -100, 100)`) before being stored — never rejected.
- BR1.3 `ResetAdjustment(type)` sets that single adjustment back to 0 and appends an `AdjustmentChanged` history entry (oldValue -> 0).
- BR1.4 `ResetAllAdjustments()` sets all 10 adjustments to 0 in a single history entry (or one entry per changed adjustment — implementation choice deferred to Code Generation, business rule only requires atomicity: either all reset or none, and it must be a single undoable step).

## BR2: Edit Pipeline Order
- BR2.1 Rendering (both client preview and server final render) MUST apply operations in this fixed order: (1) Rotation, (2) Flip, (3) Crop, (4) Color/tone Adjustments (Exposure, Contrast, Saturation, Brightness, Temperature, Tint, Highlights, Shadows, Sharpening, Vignette, in any internal order among themselves since they are independent per-pixel operations).
- BR2.2 Crop coordinates are always interpreted relative to the image AFTER rotation/flip has been applied, never relative to the original unrotated image.

## BR3: Crop Validation
- BR3.1 Crop region must be fully contained within the (rotated/flipped) image bounds: `0 <= X`, `0 <= Y`, `X + Width <= ImageWidth`, `Y + Height <= ImageHeight`.
- BR3.2 Minimum crop size: `Width >= 10 AND Height >= 10` (pixels).
- BR3.3 If `AspectRatioLock` is set to a value other than FreeForm/Original, then `Width / Height` MUST exactly equal the target ratio (0% tolerance) — e.g., for Square, `Width == Height`; for FourThree, `Width / Height == 4/3`. Requests violating this are rejected with a validation error (the UI is expected to only ever submit exact-ratio crop boxes when a ratio is locked, so a violation indicates a client bug or tampered request).

## BR4: Preset Application (Partial Overwrite)
- BR4.1 A preset's `AdjustmentValues` map may contain a non-null value for any subset of the 10 adjustment types.
- BR4.2 `ApplyPreset(photoId, presetId)`: for each `AdjustmentType` where the preset's map has a non-null value, set the photo's current `EditState.Adjustments[type]` to that value. For `AdjustmentType`s absent or null in the preset's map, the photo's current value is left unchanged.
- BR4.3 Applying a preset never modifies `Crop`, `Rotation`, `FlipHorizontal`, or `FlipVertical`.
- BR4.4 A single `PresetApplied` history entry is recorded per application, capturing enough delta information (which adjustments changed, their old and new values) to fully undo the preset application as one atomic step.
- BR4.5 `AppliedPresetId` is updated to reference the applied preset (informational tracking only, per domain model note).

## BR5: Custom Preset Management
- BR5.1 `SavePreset(photoId, name)`: captures the photo's CURRENT adjustment values as a full map (all 10 types populated, since a save-from-current-state action is defining every value explicitly, not a partial preset). Crop/rotation/flip are never included in a preset.
- BR5.2 Preset name must be non-empty (validation error if blank).
- BR5.3 `RenamePreset`/`DeletePreset` on a preset where `IsBuiltIn == true` MUST be rejected (built-in presets are immutable/read-only).
- BR5.4 Deleting a custom preset does not affect any photo's `CurrentEditState` or history that previously applied it — the applied adjustment values were already copied into the photo's state at application time (per BR4.2), so deletion of the source preset is safe.

## BR6: Preset Import/Export
- BR6.1 `ImportPreset(fileBytes)`: parse the file as the defined preset export format (JSON). If parsing fails or the schema is invalid, reject with a validation error — no preset is created.
- BR6.2 If the imported preset's name collides with an existing preset (built-in or custom) owned/visible to this user, auto-append a numeric suffix in the form `"{name} ({n})"` where `n` starts at 2 and increments until unique (e.g., "Vintage" -> "Vintage (2)" -> "Vintage (3)").
- BR6.3 `ExportPreset(presetId)`: serialize the preset's `Name` and `AdjustmentValues` map to the same JSON format used by import. Round-trip property: `Import(Export(p))` must produce a preset with adjustment values exactly equal to `p`'s (name may differ only due to BR6.2 suffixing if a collision occurs on import).

## BR7: Undo/Redo/Revert
- BR7.1 History is persistent (stored with the photo, survives across sessions) and unlimited in length.
- BR7.2 `Undo(photoId)`: move the `IsCurrentPosition` marker one entry back; reconstruct `CurrentEditState` by replaying all delta entries from the original state up to (and including) the new current position.
- BR7.3 `Redo(photoId)`: move the `IsCurrentPosition` marker one entry forward (only valid if a "future" entry exists, i.e., user has previously undone); reconstruct state the same way.
- BR7.4 Making a new edit while NOT at the latest history position (i.e., after some undos) truncates any "future" (redo-able) entries beyond the current position before appending the new entry — standard undo-stack semantics (matches common editor behavior; redo history is lost once a new divergent edit is made).
- BR7.5 `RevertToOriginal(photoId)`: appends a new history entry that resets Crop/Rotation/Flip/Adjustments to their original (empty/default) values. This is itself one undoable entry — calling `Undo` immediately after a revert restores the pre-revert state.
- BR7.6 `GetCurrentEditState(photoId)` (used when reopening a photo) returns the state reconstructed from the original plus all delta entries up to `IsCurrentPosition` — i.e., exactly what BR7.2/BR7.3 would compute, without requiring an explicit undo/redo call.

## BR8: Upload Validation
- BR8.1 Accepted content types: JPEG, PNG, WebP, HEIC (by validated magic bytes/content sniffing, not just file extension or client-supplied Content-Type header, per SECURITY-05/SECURITY-09).
- BR8.2 Maximum file size: 25 MB. Requests exceeding this are rejected before the full body is read into memory where feasible (streamed size check).
- BR8.3 Maximum image dimension: 8000x8000 pixels (either dimension). Images exceeding this are rejected after decoding dimensions, before persistence.
- BR8.4 HEIC uploads are transcoded to JPEG for thumbnail/preview generation; the original HEIC binary is retained unmodified as `OriginalImageData`.

## BR9: Authorization
- BR9.1 Every operation referencing a `PhotoId` or `PresetId` (for custom presets) MUST verify `OwnerUserId == currentUserId` before proceeding; mismatches return an authorization error (not "not found", to avoid leaking existence — though for this personal-scale app, a simple 403/404 distinction is an acceptable implementation choice deferred to Code Generation).
- BR9.2 Built-in presets are readable by all authenticated users but not owned by any specific user (no ownership check needed for read/apply; only relevant for the reject-on-rename/delete rule in BR5.3).

## BR10: Session and Authentication Policy
- BR10.1 Sessions use sliding expiration: 7 days of inactivity invalidates the session; any authenticated request resets the 7-day countdown.
- BR10.2 Explicit logout immediately invalidates the session server-side (not just client-side token discard).
- BR10.3 Login lockout: after 5 failed login attempts for the same account within a 15-minute window, further attempts for that account are rejected for 15 minutes, regardless of correctness of credentials during the lockout window.
- BR10.4 Passwords are hashed with an adaptive algorithm (bcrypt or Argon2) with a per-password salt; plaintext passwords are never persisted or logged (SECURITY-12).

## BR11: Export/Render
- BR11.1 `RenderFinal` applies the pipeline order from BR2.1 against `OriginalImageData` using the photo's `CurrentEditState`, producing output in the requested format (JPEG/PNG/WebP) at the requested quality/resolution.
- BR11.2 Rendering the same `CurrentEditState` against the same `OriginalImageData` multiple times MUST produce visually equivalent output each time (deterministic — no randomness in the render pipeline).
- BR11.3 On any internal render failure, return a generic error to the client (no stack trace/internal details, per SECURITY-15) and do not deliver a partial or corrupt file.


## Addendum: Scope Expansion — Advanced Adjustments & Presets (Approved Change)

### BR12: Advanced Adjustment Ranges
- BR12.1 `FilmGrain`, `Clarity`, `Texture`, `Dehaze` follow the standard [-100, 100] range, default 0, silent clamping (same as BR1).
- BR12.2 `PortraitBlur` uses range [0, 100], default 0, silent clamping. Negative values are clamped to 0 (there is no "negative blur").

### BR13: Portrait Blur Segmentation Pipeline
- BR13.1 When `PortraitBlur > 0`, the render pipeline runs ML-based person/subject segmentation on the image AFTER rotation/flip but BEFORE crop (segmentation works best on the full, correctly-oriented image; cropping first could cut off part of the subject needed for accurate segmentation).
- BR13.2 The segmentation model produces a per-pixel mask (foreground/subject vs. background probability). A Gaussian blur is applied to background pixels (per the mask) at a radius proportional to the `PortraitBlur` value (0 = no blur, 100 = maximum configured blur radius).
- BR13.3 If segmentation fails (e.g., no clear subject detected, model error), the render falls back to no blur applied (fail-safe default) rather than erroring the entire export — logged as a warning (SECURITY-03), not surfaced as a user-facing error.
- BR13.4 Crop, further rotation, and color/tone adjustments are applied AFTER the blur composite step, consistent with the existing pipeline order (BR2.1), now extended to: Rotate/Flip -> Segmentation+Blur (if PortraitBlur > 0) -> Crop -> Color/tone Adjustments.

### BR15: Preset Application Model — Revised (Approved Change)
**Supersedes BR4.2/BR4.4's original partial-overwrite behavior.** Applying a preset no longer
mutates the manual `Adjustments` dictionary at all. Instead:
- BR15.1 `EditState` gains `AppliedPresetId` (existing) and `PresetIntensity` (new, range [0,100], default 100).
- BR15.2 `ApplyPreset` sets `AppliedPresetId` and resets `PresetIntensity` to 100 (full strength) — it does NOT write any values into `Adjustments`.
- BR15.3 A new `SetPresetIntensity(photoId, intensity)` operation adjusts the 0-100 blend slider for the currently applied preset; throws if no preset is applied.
- BR15.4 The preset's visual effect is computed only at render time (client preview and server export), by blending: for each adjustment type the preset defines, `effective = lerp(manualValue, presetValue, intensity/100)`. Adjustment types the preset does not define remain at their manual value regardless of intensity.
- BR15.5 Undo/redo of `ApplyPreset` and `SetPresetIntensity` follow the same delta-based history model (BR7) as before, now storing intensity transitions instead of adjustment-value transitions.
- BR15.6 Manually moving an adjustment slider while a preset is applied has no special interaction with the preset — it simply changes the "manual" baseline that the preset blends from/to.

### BR14: Researched Built-In Preset Catalog
- BR14.1 The built-in catalog contains exactly 15 balanced, original ChardPhotoEditor looks: Clean Pop, Bright and Airy, Soft Portrait, Golden Hour, Alpine Crisp, Coastal Cool, Cinematic Teal, Moody Ember, Analog Fade, Vintage Grain, Classic Monochrome, Noir Contrast, Tokyo Neon, Kyoto Quiet, and Sakura Pastel.
- BR14.2 Preset definitions are selective maps: only adjustments that contribute to the intended look are included. Omitted adjustments continue to use the user's manual value under BR15 blending.
- BR14.3 Built-in preset values must use recognized `AdjustmentType` names, remain within each type's range, have unique IDs and names, and never include `PortraitBlur` because that effect is subject-dependent.
- BR14.4 Catalog aesthetics and values are original to ChardPhotoEditor. Public photography/editing sources may inform visual principles and category coverage, but proprietary preset files, LUTs, XMP definitions, and protected parameter sets must not be copied.
- BR14.5 The catalog migration must be transactional, idempotent, restricted to built-in rows, and paired with a rollback path that restores the pre-migration built-in catalog. Custom user presets must never be changed.
- BR14.6 Browser preview and server export must implement every adjustment used by a built-in preset with equivalent direction and bounded visual tolerance. Identical inputs must remain deterministic.
- BR14.7 The authoritative catalog rationale and source provenance are documented in `aidlc-docs/construction/preset-improvement/preset-research.md`.
