# Application Design (Consolidated)

This document consolidates the Application Design stage artifacts for ChardPhotoEditor. See individual files for full detail:
- `components.md` — component definitions and responsibilities
- `component-methods.md` — method signatures per component
- `services.md` — service layer orchestration
- `component-dependency.md` — dependency matrix and data flow

## Summary of Key Decisions

1. **4 components**: Identity, PhotoLibrary, EditEngine (includes preset management), RenderExport.
2. **Granular methods**: Interfaces mirror individual user stories (e.g., `CropPhoto`, `RotatePhoto`, `SetAdjustment`, `ApplyPreset`, `Undo`) rather than one generic edit method.
3. **2 services**: `IdentityService` and `PhotoEditingService` (the latter orchestrating PhotoLibrary + EditEngine + RenderExport as a single cohesive editing workflow).
4. **Independent render implementations**: Client (TypeScript/Canvas) and server (C#) each implement adjustment math independently against a shared, versioned JSON edit-instruction schema — no shared executable code.
5. **Layered architecture**: Controllers -> Services -> Repositories/Data Access, recommended as the appropriate pattern for this personal-scale, self-hosted ASP.NET Core application (Clean/Onion architecture's extra ceremony not justified at this scale).
6. **Monolithic, in-process communication**: All backend components communicate via direct in-process calls (DI), not network calls — consistent with personal/self-hosted scale from requirements.

## Component-to-Story Coverage Check

All 22 approved user stories map to at least one component:

| Story Group | Component(s) |
|---|---|
| AUTH-1, AUTH-2, AUTH-3 | Identity |
| LIB-1, LIB-2, LIB-3 | PhotoLibrary |
| CROP-1, CROP-2, CROP-3 | EditEngine |
| ADJ-1 through ADJ-6 | EditEngine |
| PRESET-1 through PRESET-6 | EditEngine |
| EXPORT-1 | RenderExport (+ EditEngine, PhotoLibrary for inputs) |

No stories are unaccounted for. No components exist without a story justifying them (no speculative/YAGNI components).

## Traceability to NFRs

- **Security Baseline**: Identity component and IdentityService are the dedicated home for auth/session logic (SECURITY-11 separation of concerns for security-critical logic). Every PhotoEditingService method requires a validated session (SECURITY-08).
- **Property-Based Testing**: EditEngine (adjustment clamping, preset partial-overwrite, undo/redo idempotence) and RenderExport (preset export/import round-trip, if serialization logic lives here vs EditEngine — confirmed as EditEngine per component boundaries) are the primary candidates for property identification in the upcoming Functional Design stage (PBT-01).
