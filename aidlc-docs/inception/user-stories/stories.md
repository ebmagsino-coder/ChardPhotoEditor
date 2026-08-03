# User Stories

**Organization**: Feature-Based
**Personas**: Quick Fixer (QF), Hobbyist Tinkerer (HT) — see `personas.md`
**Format**: INVEST-compliant stories with comprehensive Given/When/Then acceptance criteria

---

## Epic: Account & Authentication

### Story AUTH-1: Register an account
**As a** new user, **I want to** register with an email and password, **so that** I have a private library to store and edit my photos.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a visitor on the registration page, when they submit a valid unused email and a password meeting the minimum policy (>= 8 characters), then an account is created and they are signed in.
- Given a visitor submits an email that is already registered, when they submit the form, then registration fails with a clear "email already in use" error and no duplicate account is created.
- Given a visitor submits a password shorter than 8 characters, when they submit the form, then registration fails with a validation error and no account is created.
- Given a visitor submits an invalid email format, when they submit the form, then registration fails with a validation error.

### Story AUTH-2: Log in and log out
**As a** registered user, **I want to** log in and log out, **so that** I can securely access only my own photo library.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a registered user on the login page, when they submit correct credentials, then they are authenticated and redirected to their photo library.
- Given a registered user submits incorrect credentials, when they submit the form, then login fails with a generic "invalid email or password" error (no indication of which field is wrong).
- Given an authenticated user, when they choose "log out," then their session is invalidated and they are redirected to the login page.
- Given repeated failed login attempts for the same account, when a threshold is exceeded, then further attempts are throttled/locked temporarily (brute-force protection).

### Story AUTH-3: Library isolation between users
**As a** registered user, **I want** my photos and presets to be private, **so that** other users cannot view or modify them.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given two distinct user accounts each with uploaded photos, when User A requests User B's photo by ID directly, then the request is denied (not just hidden in the UI).
- Given User A is authenticated, when User A lists their library, then only photos they uploaded are returned.
- Given User A attempts to apply/edit/delete a photo owned by User B via direct API request, then the operation is rejected with an authorization error.

---

## Epic: Library & Upload

### Story LIB-1: Upload a photo
**As a** user, **I want to** upload a photo from my device, **so that** I can start editing it.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given an authenticated user on the library page, when they select and upload a JPEG, PNG, WebP, or HEIC file within size limits, then the photo is stored, a thumbnail is generated, and it appears in their library.
- Given a user uploads a file with an unsupported extension or content-type, when the upload is processed, then it is rejected with a clear error and nothing is persisted.
- Given a user uploads a HEIC file, when the upload completes, then a web-displayable (e.g., JPEG) preview/thumbnail is generated while the original HEIC binary is retained.
- Given a user uploads a file exceeding the maximum allowed size, when the upload is attempted, then it is rejected with a clear "file too large" error before the full file is persisted.
- Given a user uploads a file that has an image extension but is not actually a valid image (e.g., renamed executable), when the upload is processed, then content validation rejects it (magic-byte/content-type check, not just extension).

### Story LIB-2: View photo library
**As a** user, **I want to** see a grid of my uploaded photos, **so that** I can pick one to edit.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given an authenticated user with uploaded photos, when they open the library, then thumbnails of all their photos are displayed.
- Given an authenticated user with no uploaded photos, when they open the library, then an empty-state message is shown (no error).
- Given a photo has been edited previously, when viewed in the library, then its thumbnail reflects the last saved edit state (not the unedited original).

### Story LIB-3: Delete a photo
**As a** user, **I want to** delete a photo from my library, **so that** I can remove ones I no longer need.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a user owns a photo, when they choose delete and confirm, then the photo (original, edit history, and any derived renders) is permanently removed from their library.
- Given a user attempts to delete a photo without confirming, when they cancel the confirmation prompt, then the photo is not deleted.
- Given a delete request for a photo the user does not own, when submitted directly via API, then it is rejected with an authorization error.

---

## Epic: Crop & Transform

### Story CROP-1: Crop a photo
**As a** user, **I want to** crop my photo using a draggable/resizable crop box, **so that** I can focus on the part of the image I care about.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a photo open in the editor, when the user drags the crop box handles, then the live preview updates to show only the selected region.
- Given a user has adjusted the crop box, when they save/apply the crop, then the crop region is stored as part of the photo's edit instructions (original image is not modified).
- Given a user selects a crop region and then reopens the editor later, then the previously saved crop is shown as the current state (per Story EDIT-2 re-editing behavior).

### Story CROP-2: Select an aspect ratio for cropping
**As a** user, **I want to** pick a common aspect ratio (1:1, 4:3, 16:9, original), **so that** my crop matches a standard format.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given the crop tool is open, when the user selects an aspect ratio option, then the crop box snaps to and is constrained to that ratio while remaining draggable/resizable.
- Given the user selects "Original," when applied, then the crop box matches the original image's aspect ratio (effectively no aspect constraint change from the source).
- Given the user has an active aspect-ratio-constrained crop box, when they select a different aspect ratio, then the crop box adjusts to the new ratio, re-centered within the image bounds.

### Story CROP-3: Rotate and flip a photo
**As a** user, **I want to** rotate my photo in 90° increments or freely, and flip it horizontally/vertically, **so that** I can correct orientation or reframe the shot.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a photo open in the editor, when the user clicks "rotate 90°," then the preview rotates by 90° and this is stored as part of the edit instructions.
- Given a photo open in the editor, when the user uses the free-rotation control, then the preview updates continuously as they drag, and the final angle is stored on release/confirm.
- Given a photo open in the editor, when the user selects "flip horizontal" or "flip vertical," then the preview mirrors accordingly and this is stored in the edit instructions.
- Given a photo has been rotated freely (non-90°), when cropped afterward, then the crop box operates on the rotated preview (rotation is applied before crop in the render pipeline).

---

## Epic: Adjustments

### Story ADJ-1: Adjust exposure, contrast, saturation, and brightness
**As a** user, **I want to** move sliders for exposure, contrast, saturation, and brightness, **so that** I can improve the look of my photo.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a photo open in the editor, when the user moves any of these sliders, then the client-side preview updates in near real time (target ~200ms) reflecting the new value.
- Given a user sets a slider to its minimum or maximum bound, then the value is clamped to that bound and the preview reflects the extreme setting without error.
- Given a user has changed one or more of these sliders, when they click "reset" for that specific adjustment, then only that adjustment returns to its default value; other adjustments are unaffected.
- Given a user has changed multiple adjustments, when they click "reset all," then all adjustments return to default values while crop/rotation/flip are unaffected.

### Story ADJ-2: Adjust white balance
**As a** user, **I want to** adjust temperature and tint, **so that** I can correct color casts in my photo.
**Personas**: HT (primary), QF (secondary)

**Acceptance Criteria**:
- Given a photo open in the editor, when the user moves the temperature or tint slider, then the live preview updates to reflect the warmer/cooler or magenta/green shift.
- Given a user sets temperature and tint to specific values, when they save, then both values are persisted independently in the edit instructions.

### Story ADJ-3: Adjust highlights and shadows
**As a** user, **I want to** adjust highlights and shadows independently, **so that** I can recover detail in bright or dark areas.
**Personas**: HT (primary), QF (secondary)

**Acceptance Criteria**:
- Given a photo open in the editor, when the user moves the highlights slider, then only bright regions of the live preview visibly change.
- Given a photo open in the editor, when the user moves the shadows slider, then only dark regions of the live preview visibly change.
- Given a user has adjusted both highlights and shadows, when saved, then both values are persisted independently.

### Story ADJ-4: Apply sharpening and vignette
**As a** user, **I want to** apply sharpening and a vignette effect, **so that** I can add clarity or a stylistic dark-edge frame to my photo.
**Personas**: HT (primary), QF (secondary)

**Acceptance Criteria**:
- Given a photo open in the editor, when the user increases the sharpening slider, then the live preview shows increased edge definition.
- Given a photo open in the editor, when the user increases the vignette slider, then the live preview shows darkened corners/edges proportional to the intensity.
- Given sharpening or vignette set to zero (default), then no visible effect is applied.

### Story ADJ-5: Undo, redo, and revert
**As a** user, **I want to** undo/redo my recent changes or revert entirely to the original, **so that** I can experiment freely without fear of losing a good result.
**Personas**: HT (primary), QF (secondary)

**Acceptance Criteria**:
- Given a user has made one or more edits (crop, rotation, or any adjustment) in this or a prior session, when they click "undo," then the most recent change is reversed and the preview reflects the prior state.
- Given a user has undone one or more changes, when they click "redo," then the most recently undone change is reapplied.
- Given a user closes the editor and reopens the same photo later, when they click "undo," then it undoes the last change from edit history persisted with the photo (undo history survives across sessions, per finalized decision: persistent, unlimited steps).
- Given a user clicks "revert to original," when confirmed, then all crop, rotation, and adjustment values are reset to the unedited original state, and this action itself becomes an entry in the undo history (so "revert" can itself be undone).
- Given a user has no changes yet made, when they view the undo control, then it is disabled/inactive (nothing to undo).

### Story ADJ-6: Reopen a previously edited photo
**As a** user, **I want** my editor to reopen with my last saved edits, **so that** I can continue editing where I left off.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a user previously edited and saved a photo (crop, adjustments, and/or applied preset), when they reopen that photo in the editor, then the editor loads showing the last saved edit state, not the original unedited image.
- Given a user reopens a previously edited photo, when they check the undo history, then prior session's changes are available to undo (per ADJ-5 persistence).

---

## Epic: Presets

### Story PRESET-1: Browse and apply a built-in preset
**As a** user, **I want to** browse curated built-in presets and apply one with a single click, **so that** I can quickly improve my photo's look without manual adjustment.
**Personas**: QF (primary), HT (secondary)

**Acceptance Criteria**:
- Given a photo open in the editor, when the user opens the preset gallery, then the researched built-in presets are shown as stable, automation-friendly text chips. The previous visual-thumbnail criterion is superseded for this iteration by the user's explicit text-only-gallery decision recorded in `preset-improvement-clarification-questions.md`.
- Given a user clicks a built-in preset, when applied, then the relevant adjustment sliders update to that preset's defined values and the live preview reflects the change immediately.
- Given a preset has been applied, when the user further moves an individual adjustment slider, then that slider's value changes independently (the preset is a starting point, not a locked state).

### Story PRESET-2: Apply a preset over existing manual adjustments
**As a** user, **I want** a preset applied after I've manually adjusted a photo to only change the values it defines, **so that** I don't lose unrelated manual tweaks.
**Personas**: HT (primary)

**Acceptance Criteria**:
- Given a user has manually set exposure and saturation, when they apply a preset that only defines contrast and white balance, then contrast and white balance take the preset's values, while exposure and saturation retain the user's manually set values (partial overwrite, per finalized decision).
- Given a user has manually set an adjustment that the applied preset also defines, when the preset is applied, then that adjustment's value is overwritten with the preset's value.
- Given a preset is applied, when checked afterward, then crop, rotation, and flip settings are unchanged (presets only affect color/tone adjustments).
- Given applying a preset changes one or more adjustment values, when the user clicks "undo," then the preset application is reversed as a single undo step, restoring the prior manual values.

### Story PRESET-3: Save a custom preset
**As a** user, **I want to** save my current adjustment state as a named custom preset, **so that** I can reuse this look on other photos later.
**Personas**: HT (primary)

**Acceptance Criteria**:
- Given a user has set adjustment values (with or without a preset as a starting point), when they choose "save as preset" and provide a name, then a new custom preset is created capturing the current adjustment values (crop/rotation excluded — presets are adjustment-only).
- Given a user attempts to save a custom preset without providing a name, when they submit, then the save is rejected with a validation error.
- Given a user saves a custom preset with a name matching an existing custom preset of theirs, when they submit, then they are informed of the conflict (distinct from the import-conflict auto-suffix behavior in PRESET-5, since this is an explicit user-named save, not an import).

### Story PRESET-4: Manage custom presets
**As a** user, **I want to** rename or delete my custom presets, **so that** I can keep my preset list organized and relevant.
**Personas**: HT (primary)

**Acceptance Criteria**:
- Given a user owns a custom preset, when they rename it to a new, non-conflicting name, then the preset is updated with the new name.
- Given a user owns a custom preset, when they delete it, then it is removed from their preset list and can no longer be applied to any photo (photos that already had it applied retain their already-applied adjustment values, since edits are a snapshot of values, not a live reference).
- Given a user attempts to manage (rename/delete) a built-in preset, then the operation is not permitted (built-in presets are read-only).

### Story PRESET-5: Import a preset file
**As a** user, **I want to** import a preset file shared by someone else, **so that** I can use looks created outside the app.
**Personas**: HT (primary), QF (secondary — receiving shared presets)

**Acceptance Criteria**:
- Given a user selects a valid preset file to import, when the import completes, then a new custom preset is added to their preset list with the imported adjustment values.
- Given a user imports a preset file with a name that matches an existing preset (built-in or custom) they have, when imported, then the new preset is saved with an auto-appended numeric suffix (e.g., "Vintage (2)") — no user prompt required (per finalized decision).
- Given a user selects an invalid or corrupted preset file, when import is attempted, then it is rejected with a clear error message and no preset is created.
- Given a user selects a file that is not a preset file at all (e.g., wrong file type), when import is attempted, then it is rejected with a clear error message.

### Story PRESET-6: Export a preset file
**As a** user, **I want to** export one of my presets (built-in or custom) to a file, **so that** I can share it with others.
**Personas**: HT (primary)

**Acceptance Criteria**:
- Given a user selects a built-in or custom preset, when they choose "export," then a downloadable preset file is generated containing that preset's adjustment values in a shareable format.
- Given a user exports a preset and later re-imports that exact file (e.g., to their own or another account), when imported, then the resulting preset's adjustment values exactly match the originally exported preset (round-trip integrity).

---

## Epic: Export

### Story EXPORT-1: Export/download an edited photo
**As a** user, **I want to** download my edited photo as a high-quality final image, **so that** I can use or share it outside the app.
**Personas**: QF, HT

**Acceptance Criteria**:
- Given a user has an edited photo open (crop, adjustments, and/or preset applied), when they choose "export" and select a format (JPEG/PNG/WebP), then the server renders the full edit instruction set against the original image and returns a downloadable file in the chosen format.
- Given a user selects a quality/resolution option during export, when the export completes, then the downloaded file honors the selected quality/resolution setting.
- Given a user exports the same photo twice without further edits, when both exports are compared, then they produce visually equivalent output (deterministic rendering of the same edit instructions).
- Given the server-side render encounters an unexpected error, when export is attempted, then the user receives a generic failure message (no internal error details exposed) and no partial/corrupt file is delivered.

---

## Story Summary

| Epic | Story Count | Primary Personas |
|---|---|---|
| Account & Authentication | 3 | QF, HT |
| Library & Upload | 3 | QF, HT |
| Crop & Transform | 3 | QF, HT |
| Adjustments | 6 | HT primary, QF secondary |
| Presets | 6 | Mixed (QF: browse/apply/import; HT: full lifecycle) |
| Export | 1 | QF, HT |
| **Total** | **22** | |
