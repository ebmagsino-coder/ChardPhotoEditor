# Application Components

## 1. Identity

**Purpose**: Manage user registration, authentication, and session lifecycle so that each user has an isolated, private photo library.

**Responsibilities**:
- Register new user accounts (email + hashed password).
- Authenticate login attempts and issue/validate sessions.
- Invalidate sessions on logout.
- Provide the current authenticated user's identity to other components for authorization checks.
- Enforce brute-force protection on login attempts (SECURITY-12).

**Related Stories**: AUTH-1, AUTH-2, AUTH-3

---

## 2. PhotoLibrary

**Purpose**: Manage the lifecycle of a user's uploaded photos — the "system of record" for original image binaries and their metadata.

**Responsibilities**:
- Accept and validate uploaded photo files (format, size, content/magic-byte validation).
- Persist original photo binary + metadata in MSSQL, scoped to the owning user.
- Generate and store thumbnails (transcoding HEIC to a web-displayable format for preview).
- List a user's photos (library view).
- Delete a photo (and its associated edit history and derived renders) when requested by its owner.
- Enforce that all operations are scoped to the requesting user's own photos (object-level authorization, SECURITY-08).

**Related Stories**: LIB-1, LIB-2, LIB-3

---

## 3. EditEngine

**Purpose**: Own the non-destructive edit model for a photo — the current edit state, its history (for undo/redo), and preset definitions applicable to edits. This is the most business-logic-heavy component in the system.

**Responsibilities**:
- Apply crop, rotation, and flip operations to a photo's current edit state.
- Apply/adjust individual adjustment values (exposure, contrast, saturation, brightness, white balance, highlights/shadows, sharpening, vignette), each independently settable and resettable.
- Maintain a persistent, unlimited-step undo/redo history per photo, tied to the photo record (survives across sessions).
- Support "revert to original," itself recorded as an undoable history entry.
- Track and load the "current" (last saved) edit state when a photo is reopened.
- Own preset definitions (built-in, read-only; custom, user-owned) and preset lifecycle: apply (partial-overwrite semantics onto current adjustment values), save current adjustments as a new named custom preset, rename/delete custom presets, import preset files (with auto-suffix on name conflicts, reject invalid files), export preset files.
- Ensure preset application never modifies crop/rotation/flip state (presets are adjustment-only).

**Related Stories**: CROP-1, CROP-2, CROP-3, ADJ-1, ADJ-2, ADJ-3, ADJ-4, ADJ-5, ADJ-6, PRESET-1, PRESET-2, PRESET-3, PRESET-4, PRESET-5, PRESET-6

**Design note**: Presets were evaluated as a candidate standalone component but merged into EditEngine per approved decision — presets are conceptually just another form of edit input (a named bundle of adjustment values) and share the same underlying adjustment data model and validation rules as manual adjustments.

---

## 4. RenderExport

**Purpose**: Turn a photo's current edit state into actual pixels — both the fast client-side preview contract and the authoritative server-side final render used for export/download.

**Responsibilities**:
- Define the shared edit-instruction schema (JSON contract) that both the client-side preview renderer and server-side final renderer consume identically.
- Server-side: render the full edit instruction set (crop, rotation, flip, adjustments) against the original stored image at high quality.
- Support export in multiple formats (JPEG/PNG/WebP) and quality/resolution options.
- Produce deterministic output — the same edit instructions against the same original always render to visually equivalent output.
- Fail closed on render errors (return generic error, no partial/corrupt file delivered, per SECURITY-15).

**Related Stories**: EXPORT-1 (primary); also the "render" half of every CROP/ADJ/PRESET story (preview rendering contract)

**Design note**: Per approved decision, the client-side (TypeScript/Canvas) and server-side (C#) renderers are **independent implementations** that both conform to the same edit-instruction schema. There is no shared executable code between frontend and backend for this — consistency is achieved by both sides implementing the same documented adjustment math against the same schema, not by code sharing.
