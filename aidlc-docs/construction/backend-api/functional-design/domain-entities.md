# Domain Entities — Backend API

Technology-agnostic domain model. Persistence details (MSSQL tables, EF Core mappings) are deferred to Infrastructure Design / Code Generation.

## User
- `UserId` (identity)
- `Email` (unique, valid email format)
- `PasswordHash` (adaptive hash, e.g., bcrypt/Argon2 — never plaintext)
- `CreatedAt`

## Photo
- `PhotoId` (identity)
- `OwnerUserId` (FK -> User, all access scoped to this)
- `OriginalImageData` (immutable binary — never modified after upload, per NFR3.1)
- `OriginalContentType` (JPEG/PNG/WebP/HEIC)
- `OriginalFileName`
- `UploadedAt`
- `CurrentEditState` (the current, last-saved EditState — see below)

## EditState (value object, embedded in / owned by Photo)
- `Crop` : CropRegion (nullable — no crop applied means full original bounds)
- `Rotation` : degrees (float, 0-360, default 0)
- `FlipHorizontal` : bool (default false)
- `FlipVertical` : bool (default false)
- `Adjustments` : map of AdjustmentType -> value (float, -100..100, default 0 for all 10 types)
- `AppliedPresetId` : nullable reference to the last preset applied (informational; does not lock further manual edits)

## CropRegion (value object)
- `X`, `Y` (top-left corner, in pixels relative to the rotated/flipped image)
- `Width`, `Height` (pixels)
- `AspectRatioLock` : nullable enum (e.g., Square, FourThree, SixteenNine, Original, FreeForm)

## AdjustmentType (enum)
`Exposure, Contrast, Saturation, Brightness, Temperature, Tint, Highlights, Shadows, Sharpening, Vignette, FilmGrain, Clarity, Texture, Dehaze, PortraitBlur`

**Addendum (scope expansion, approved by user)**: 5 new adjustment types added beyond the original 10:
- `FilmGrain` — simulated film grain/noise overlay, range -100..100 (0 = no grain), per business-rules.md BR1 uniform range convention.
- `Clarity` — local contrast enhancement (mid-tone edge contrast boost), range -100..100.
- `Texture` — fine-detail enhancement (distinct from Sharpening, which affects edge definition broadly; Texture targets fine surface detail), range -100..100.
- `Dehaze` — atmospheric haze removal/addition, range -100..100 (positive = remove haze, negative = add haze/fog).
- `PortraitBlur` — ML-based background blur via automatic subject/background segmentation, range 0..100 (0 = no blur, 100 = maximum blur strength on the segmented background). Unlike other adjustments, this one is one-directional (no negative values) since "blur strength" has no meaningful negative direction.

All 5 follow the same clamping/default (0)/silent-clamp-on-out-of-range rules as the original 10 (BR1), except PortraitBlur's range is 0..100 instead of -100..100.

## EditHistoryEntry
- `EntryId` (identity)
- `PhotoId` (FK -> Photo)
- `SequenceNumber` (ordering within this photo's history)
- `ChangeType` : enum (CropChanged, RotationChanged, FlipChanged, AdjustmentChanged, PresetApplied, RevertedToOriginal)
- `DeltaPayload` : structured data describing exactly what changed (shape depends on ChangeType — see business-rules.md)
- `CreatedAt`
- `IsCurrentPosition` : bool (marks where in the undo/redo timeline the photo currently sits — supports redo after undo)

## Preset
- `PresetId` (identity)
- `Name`
- `IsBuiltIn` : bool (true = read-only, seeded; false = user-owned custom preset)
- `OwnerUserId` : nullable (null for built-in presets; set for custom presets)
- `AdjustmentValues` : map of AdjustmentType -> value | null (null/absent = "does not touch this adjustment")
- `CreatedAt`

## Relationships
- User (1) -> (many) Photo
- User (1) -> (many) Preset (custom only; built-in presets have no owner)
- Photo (1) -> (many) EditHistoryEntry
- Photo (1) -> (0..1) currently-referenced Preset (via `AppliedPresetId`, informational only — not a hard foreign-key constraint on lifecycle, since deleting a preset must not corrupt photos that used it, per PRESET-4 acceptance criteria)
