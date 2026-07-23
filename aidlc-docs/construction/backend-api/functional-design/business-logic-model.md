# Business Logic Model — Backend API

## Core Workflows

### Workflow 1: Upload Photo (LIB-1)
1. Validate content-type via magic bytes (BR8.1).
2. Validate size (BR8.2) and dimensions (BR8.3) — reject with clear error if either fails.
3. Persist `OriginalImageData` (immutable) + metadata.
4. If HEIC, transcode a JPEG preview/thumbnail (BR8.4); otherwise generate thumbnail directly.
5. Initialize `CurrentEditState` to defaults (no crop, 0 rotation, no flip, all adjustments 0).
6. Return new `Photo` with `PhotoId`.

### Workflow 2: Apply an Adjustment Change (ADJ-1..4)
1. Verify caller owns `PhotoId` (BR9.1).
2. Clamp incoming value to [-100, 100] (BR1.2).
3. Compute delta (`oldValue` from current state, `newValue` = clamped input).
4. If not at latest history position, truncate future entries (BR7.4).
5. Append `AdjustmentChanged` history entry; advance `IsCurrentPosition`.
6. Update `CurrentEditState.Adjustments[type]` = newValue.
7. Return updated `EditState`.

### Workflow 3: Apply Crop (CROP-1, CROP-2)
1. Verify ownership.
2. Validate crop region (BR3.1-BR3.3); reject with validation error on failure.
3. Compute delta (`oldRegion`, `newRegion`).
4. Truncate future entries if needed (BR7.4); append `CropChanged` entry.
5. Update `CurrentEditState.Crop`.

### Workflow 4: Rotate/Flip (CROP-3)
1. Verify ownership.
2. Compute delta for rotation angle change and/or flip flag change.
3. Truncate future entries if needed; append `RotationChanged`/`FlipChanged` entry (or entries).
4. Update `CurrentEditState.Rotation` / `FlipHorizontal` / `FlipVertical`.
5. **Note**: Since crop coordinates are relative to post-rotation/flip image (BR2.2), changing rotation/flip after a crop already exists may require recomputing or invalidating the existing crop region — deferred as an explicit business rule to confirm in Code Generation planning if ambiguous; default assumption is the UI re-derives crop bounds against the newly rotated image and issues a fresh CropChanged if the existing crop no longer fits.

### Workflow 5: Apply Preset (PRESET-1, PRESET-2)
1. Verify ownership of photo; verify preset exists and is visible to user (built-in, or custom+owned).
2. For each `AdjustmentType` in preset's map with non-null value: compute delta (oldValue -> presetValue) (BR4.2).
3. Append single `PresetApplied` history entry containing all individual adjustment deltas + `presetId` (BR4.4).
4. Update `CurrentEditState.Adjustments` for changed types only; update `AppliedPresetId` (BR4.5).

### Workflow 6: Save Custom Preset (PRESET-3)
1. Verify ownership of photo; validate `name` non-empty (BR5.2).
2. Capture full current `Adjustments` map (all 10 types, BR5.1).
3. Create new `Preset` with `IsBuiltIn = false`, `OwnerUserId = currentUserId`.

### Workflow 7: Import Preset (PRESET-5)
1. Parse file bytes as JSON against the preset export schema (BR6.1); reject on parse/schema failure.
2. Check for name collision against user's visible presets (built-in + own custom); auto-suffix if needed (BR6.2).
3. Create new custom `Preset` owned by the importing user.

### Workflow 8: Export Preset (PRESET-6)
1. Verify preset is visible to user (built-in, or custom+owned).
2. Serialize `Name` + `AdjustmentValues` to JSON per BR6.3.
3. Return file bytes for download.

### Workflow 9: Undo / Redo / Revert (ADJ-5)
1. **Undo**: verify a "past" entry exists (`IsCurrentPosition` > 0); move position back one; recompute `CurrentEditState` by replaying deltas from original through the new position (BR7.2).
2. **Redo**: verify a "future" entry exists beyond current position; move position forward one; recompute state (BR7.3).
3. **Revert to Original**: append a `RevertedToOriginal` entry capturing the full prior state as its "undo data" (BR7.5); reset `CurrentEditState` to defaults.

### Workflow 10: Reopen Photo (ADJ-6)
1. Verify ownership.
2. Return `CurrentEditState` (already-maintained current state — no special "re-derivation" logic needed since Workflow 2-9 keep it in sync with `IsCurrentPosition`).

### Workflow 11: Export/Final Render (EXPORT-1)
1. Verify ownership.
2. Load `OriginalImageData` + `CurrentEditState`.
3. Apply pipeline: rotate/flip -> crop -> adjustments (BR2.1), at the requested output format/quality (BR11.1).
4. Return rendered bytes, or generic error on failure (BR11.3).

### Workflow 12: Register / Login / Logout (AUTH-1, AUTH-2)
1. **Register**: validate email format + uniqueness, password length >= 8; hash password (BR10.4); create `User`.
2. **Login**: check lockout state (BR10.3) first; if locked, reject regardless of credentials; else verify password hash; on success issue session (sliding 7-day expiration, BR10.1) and reset failed-attempt counter; on failure increment failed-attempt counter.
3. **Logout**: invalidate session server-side immediately (BR10.2).

---

## PBT-01: Testable Property Identification

Per the Property-Based Testing extension (full enforcement), the following components/functions are identified as having testable properties. These will be carried forward as concrete PBT requirements into Code Generation.

| Function / Area | Property Category | Property Statement |
|---|---|---|
| `ClampAdjustmentValue(value)` | Invariant | For any input value, output is always within [-100, 100]; if input already in range, output equals input (identity within range) |
| `ApplyPreset` (BR4.2) | Invariant | After applying any preset, adjustments NOT in the preset's map are unchanged; adjustments IN the preset's map exactly equal the preset's value |
| `ApplyPreset` (BR4.3) | Invariant | Crop/Rotation/Flip fields are never modified by `ApplyPreset`, for any preset/photo combination |
| `Export` -> `Import` (BR6.3) | Round-trip | `Import(Export(preset)).AdjustmentValues == preset.AdjustmentValues` for any generated preset (assuming no name collision on import) |
| `Undo` after `Redo` / `Redo` after `Undo` | Round-trip (inverse pair) | `Undo(Redo(state)) == state` and `Redo(Undo(state)) == state`, for any state with valid history in both directions |
| `RevertToOriginal` then `Undo` | Round-trip | `Undo(RevertToOriginal(state)) == state` for any prior state |
| `ResetAdjustment` / `ResetAllAdjustments` | Idempotence | `ResetAllAdjustments(ResetAllAdjustments(state)) == ResetAllAdjustments(state)` — applying reset twice equals applying it once |
| History replay reconstruction (BR7.2/7.6) | Invariant | Replaying all delta entries from original state up to `IsCurrentPosition` always produces a state where every field is within its valid domain (adjustments in [-100,100], crop within image bounds) — i.e., replay never produces an invalid state if each individual delta was valid when recorded |
| `ImportPreset` name collision resolution (BR6.2) | Invariant | The resulting preset name after auto-suffixing is always unique among the user's visible presets, for any sequence of imports of presets with colliding names |
| `RenderFinal` determinism (BR11.2) | Oracle / Invariant | For any fixed `(OriginalImageData, EditState)` pair, two separate invocations of `RenderFinal` produce byte-for-byte or pixel-equivalent output (no randomness) |
| Crop validation (BR3.1-BR3.3) | Invariant | Any crop region accepted by validation satisfies: fully within bounds, >= 10x10, and (if ratio-locked) exact ratio match — for all generated valid inputs; any region violating one of these is always rejected |
| Password hashing (BR10.4) | Round-trip (verify, not decrypt) | `VerifyPassword(password, Hash(password)) == true` for any generated password meeting the minimum policy; `VerifyPassword(differentPassword, Hash(password)) == false` with overwhelming probability |

**No PBT properties identified** for: simple CRUD list/get operations (`ListPhotos`, `GetPhoto`, `ListPresets`) — these have no interesting mathematical property beyond "returns what was stored," which is adequately covered by example-based tests (per PBT-10, complementary strategy).

### Addendum: Scope Expansion — New Testable Properties (Approved Change)

| Function / Area | Property Category | Property Statement |
|---|---|---|
| `ClampAdjustmentValue` for `FilmGrain`/`Clarity`/`Texture`/`Dehaze` | Invariant | Same clamping invariant as original 10 types — output always in [-100, 100] |
| `ClampAdjustmentValue` for `PortraitBlur` | Invariant | Output always in [0, 100]; negative input always clamped to 0 |
| Segmentation fallback (BR13.3) | Invariant | For any input where segmentation fails/throws, `RenderFinal` still returns a valid (non-blurred) image rather than propagating the error |
| New preset partial-overwrite (BR14.2) | Invariant | Same as existing PBT-01 preset partial-overwrite property — new presets (Japan variants, Matte, Cinematic, Dramatic) obey the same partial-overwrite contract as built-in presets |

**No PBT properties identified** for the actual visual/aesthetic output of grain/clarity/texture/dehaze effects or the specific preset adjustment values chosen for "Japan vibes" — these are subjective, designed values with no mathematical invariant to test; covered by manual visual review and example-based smoke tests only (render doesn't throw, produces valid image bytes).

These properties will be implemented using **FsCheck** (selected per requirements.md's NFR5/PBT-09 guidance for .NET) during Code Generation, alongside example-based tests for each story's concrete acceptance criteria (per PBT-10).
