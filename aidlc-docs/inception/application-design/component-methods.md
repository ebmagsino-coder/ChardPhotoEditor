# Component Methods

**Note**: Method signatures below define interfaces and high-level purpose only. Detailed business rules (exact clamping formulas, exact preset partial-overwrite algorithm, exact undo-history data structure) are defined later in Functional Design (per-unit, Construction phase).

## Identity

| Method | Input | Output | Purpose |
|---|---|---|---|
| `Register(email, password)` | email: string, password: string | UserId or ValidationError | Create a new user account with hashed password |
| `Login(email, password)` | email: string, password: string | SessionToken or AuthError | Authenticate credentials and issue a session |
| `Logout(sessionToken)` | sessionToken: string | Success | Invalidate the current session |
| `ValidateSession(sessionToken)` | sessionToken: string | UserId or Unauthenticated | Verify a session token is valid and return the associated user (used by other components for authz) |

## PhotoLibrary

| Method | Input | Output | Purpose |
|---|---|---|---|
| `UploadPhoto(userId, fileStream, fileName, contentType)` | userId, binary stream, metadata | PhotoId or ValidationError | Validate and persist a new original photo, generate thumbnail |
| `GetPhoto(userId, photoId)` | userId, photoId | Photo or NotFound/Forbidden | Retrieve a single photo's metadata + latest edit-state summary, scoped to owner |
| `ListPhotos(userId)` | userId | Photo[] | Return all photos owned by the user (for library grid) |
| `DeletePhoto(userId, photoId)` | userId, photoId | Success or NotFound/Forbidden | Delete a photo, its edit history, and derived renders |
| `GetThumbnail(userId, photoId)` | userId, photoId | image bytes or NotFound/Forbidden | Retrieve the current-state thumbnail for display |

## EditEngine

| Method | Input | Output | Purpose |
|---|---|---|---|
| `GetCurrentEditState(userId, photoId)` | userId, photoId | EditState (crop, rotation, flip, adjustments, appliedPresetRef) | Load the last saved edit state when reopening a photo |
| `CropPhoto(userId, photoId, cropRegion)` | userId, photoId, cropRegion (x, y, w, h, aspectRatio) | EditState | Apply/update crop region |
| `RotatePhoto(userId, photoId, angle)` | userId, photoId, angle (degrees) | EditState | Apply rotation (90° increments or free angle) |
| `FlipPhoto(userId, photoId, axis)` | userId, photoId, axis (horizontal/vertical) | EditState | Apply flip |
| `SetAdjustment(userId, photoId, adjustmentType, value)` | userId, photoId, adjustmentType (enum: Exposure, Contrast, Saturation, Brightness, Temperature, Tint, Highlights, Shadows, Sharpening, Vignette), value | EditState | Set a single adjustment value (clamped to valid range) |
| `ResetAdjustment(userId, photoId, adjustmentType)` | userId, photoId, adjustmentType | EditState | Reset a single adjustment to default |
| `ResetAllAdjustments(userId, photoId)` | userId, photoId | EditState | Reset all adjustments to default (crop/rotation/flip unaffected) |
| `Undo(userId, photoId)` | userId, photoId | EditState | Revert the most recent history entry |
| `Redo(userId, photoId)` | userId, photoId | EditState | Reapply the most recently undone history entry |
| `RevertToOriginal(userId, photoId)` | userId, photoId | EditState | Reset crop/rotation/flip/adjustments to original; recorded as an undoable history entry |
| `ApplyPreset(userId, photoId, presetId)` | userId, photoId, presetId | EditState | Apply a preset's adjustment values on top of current manual adjustments (partial overwrite: only adjustments the preset defines are changed) |
| `SavePreset(userId, photoId, presetName)` | userId, photoId, presetName | PresetId or ValidationError | Save the photo's current adjustment values as a new named custom preset |
| `RenamePreset(userId, presetId, newName)` | userId, presetId, newName | Success or NotFound/Forbidden/ValidationError | Rename a custom preset (built-in presets rejected) |
| `DeletePreset(userId, presetId)` | userId, presetId | Success or NotFound/Forbidden | Delete a custom preset (built-in presets rejected) |
| `ImportPreset(userId, fileStream)` | userId, preset file bytes | PresetId or ValidationError | Parse and validate a preset file, auto-suffixing name on conflict |
| `ExportPreset(userId, presetId)` | userId, presetId | file bytes or NotFound/Forbidden | Serialize a preset (built-in or custom) to a shareable file |
| `ListPresets(userId)` | userId | Preset[] | List built-in + the user's custom presets |

## RenderExport

| Method | Input | Output | Purpose |
|---|---|---|---|
| `GetEditInstructionSchema()` | none | JSON Schema | Expose the shared edit-instruction contract used by both client preview and server render |
| `RenderPreview(editState)` | EditState (client-side only, not a network call — documented for symmetry with server render) | preview pixels | Client-side (TypeScript) reference for real-time preview; implemented independently in the frontend, listed here for architectural completeness |
| `RenderFinal(userId, photoId, exportFormat, quality)` | userId, photoId, exportFormat (JPEG/PNG/WebP), quality/resolution options | image bytes or RenderError | Server-side authoritative render of the full edit instruction set against the original image, for download |
