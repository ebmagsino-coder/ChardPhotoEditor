# Application Design Plan

**Input**: `aidlc-docs/inception/requirements/requirements.md`, `aidlc-docs/inception/user-stories/stories.md`

## Scope Assessment

Based on requirements and stories, the system decomposes into 5 candidate high-level components:
1. **Identity** — registration, login/logout, session management, per-user isolation (AUTH-1/2/3)
2. **PhotoLibrary** — upload, storage, thumbnail generation, library listing, delete (LIB-1/2/3)
3. **EditEngine** — non-destructive edit instructions: crop/rotate/flip, adjustments, preset application, undo/redo/revert history (CROP-1/2/3, ADJ-1..6, PRESET-2)
4. **PresetCatalog** — built-in presets, custom preset save/manage, import/export (PRESET-1, PRESET-3..6)
5. **RenderExport** — client-side preview rendering contract + server-side final high-quality render/export (EXPORT-1, and the rendering half of ADJ/CROP/PRESET stories)

## Execution Checklist

- [x] Step 1: Confirm component boundaries (see Question 1) — RESULT: 4 components (Identity, PhotoLibrary, EditEngine [incl. presets], RenderExport)
- [x] Step 2: Confirm component method-level interface style (see Question 2) — RESULT: Granular, per-story methods
- [x] Step 3: Confirm service layer orchestration approach (see Question 3 + Clarification) — RESULT: 2 services (IdentityService, PhotoEditingService)
- [x] Step 4: Confirm dependency/communication pattern between frontend preview and backend render (see Question 4) — RESULT: Independent implementations, shared JSON edit-instruction contract, no shared code
- [x] Step 5: Confirm architectural/design pattern preference (see Question 5) — RESULT: Delegated; recommending Layered architecture (Controllers -> Services -> Repositories) as best fit for personal-scale self-hosted ASP.NET Core app
- [x] Step 6: Generate `aidlc-docs/inception/application-design/components.md`
- [x] Step 7: Generate `aidlc-docs/inception/application-design/component-methods.md`
- [x] Step 8: Generate `aidlc-docs/inception/application-design/services.md`
- [x] Step 9: Generate `aidlc-docs/inception/application-design/component-dependency.md`
- [x] Step 10: Generate `aidlc-docs/inception/application-design/application-design.md` (consolidated)
- [x] Step 11: Validate design completeness and consistency against all 22 stories — all 22 stories mapped, no gaps
- [x] Step 12: Present for review and approval — APPROVED by user

## Finalized Decisions

- **Components (4 total)**: Identity, PhotoLibrary, EditEngine (owns crop/rotate/flip, adjustments, undo/redo/revert history, AND preset apply/save/manage/import/export — presets are edit-related state owned by EditEngine), RenderExport.
- **Method granularity**: Per-story granular methods (e.g., `CropPhoto()`, `RotatePhoto()`, `AdjustExposure()`, `ApplyPreset()`, `SavePreset()`, `ImportPreset()`, `ExportPreset()`, `Undo()`, `Redo()`, `RevertToOriginal()`) rather than one generic `ApplyEdit()`.
- **Services (2 total)**: `IdentityService` (wraps Identity component) and `PhotoEditingService` (orchestrates PhotoLibrary + EditEngine + RenderExport — a single coarse-grained service since these three components are almost always used together in a single editing session).
- **Client/Server render relationship**: Independent implementations on each side (TypeScript/Canvas frontend, C#/ImageSharp-or-SkiaSharp backend), coordinated only through a shared, versioned JSON edit-instruction schema. No shared executable code between frontend and backend.
- **Backend architectural pattern**: Layered architecture (Controllers -> Services -> Repositories/Data Access) — recommended as the best fit for a personal-scale, self-hosted ASP.NET Core application; avoids the extra ceremony of Clean/Onion architecture that isn't justified at this scale.

---

## Clarifying Questions

### Question 1: Component Boundaries
Do the 5 proposed components (Identity, PhotoLibrary, EditEngine, PresetCatalog, RenderExport) match how you want the system organized, or would you prefer a different grouping?

A) Use the 5 proposed components as-is
B) Merge PhotoLibrary and EditEngine into a single "Photo" component (since every photo always has associated edit state) — 4 components total
C) Merge PresetCatalog into EditEngine (presets are just another edit input) — 4 components total
X) Other (please describe after [Answer]: tag below)

[Answer]: C

### Question 2: Component Method Interface Style
At this design stage we define method signatures (not full business logic — that's Functional Design later). What level of interface detail do you want?

A) Simple CRUD-style methods per component (e.g., `UploadPhoto()`, `GetPhoto(id)`, `DeletePhoto(id)`, `ApplyEdit(id, editInstructions)`) without deep sub-operation breakdown
B) More granular methods that mirror each user story closely (e.g., separate `CropPhoto()`, `RotatePhoto()`, `AdjustExposure()`, `ApplyPreset()`, `Undo()`, `Redo()`, `RevertToOriginal()` rather than one generic `ApplyEdit()`)
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 3: Service Layer Orchestration
How should the service layer be organized to orchestrate these components?

A) One service per component (IdentityService, PhotoLibraryService, EditEngineService, PresetCatalogService, RenderExportService), each a thin orchestrator over its component's logic and data access
B) A smaller number of coarser-grained services that each orchestrate multiple components (e.g., a single "PhotoEditingService" spanning PhotoLibrary + EditEngine + RenderExport, plus a separate "PresetService" and "IdentityService")
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 4: Client Preview vs Server Render Contract
Requirements specify hybrid processing: client-side live preview, server-side final render. How should these two rendering implementations relate to each other architecturally?

A) Independent implementations: the frontend (TypeScript/Canvas) and backend (C#/ImageSharp or SkiaSharp) each implement the same adjustment math independently, coordinated only by a shared, well-documented edit-instruction schema (JSON contract) — no shared code
B) Shared logic via a common specification/algorithm document that both sides implement identically, with property-based tests (oracle-style, per PBT-05) verifying the backend's render matches the frontend's preview math within tolerance for the same edit instructions
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 5: Design Pattern Preference
Do you have a preferred architectural/design pattern for the backend component structure?

A) Layered architecture (Controllers -> Services -> Repositories/Data Access) — straightforward, well-understood, appropriate for this scale
B) Clean/Onion architecture with explicit domain layer separate from infrastructure — more structure, more upfront ceremony
C) No strong preference — recommend the best fit for a personal-scale self-hosted ASP.NET Core app
X) Other (please describe after [Answer]: tag below)

[Answer]: C
