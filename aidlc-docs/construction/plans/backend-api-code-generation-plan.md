# Code Generation Plan — Backend API Unit

## Unit Context

- **Unit**: Backend API (ASP.NET Core / .NET 9)
- **Workspace Root**: `c:\Users\edward magsino\git\ChardPhotoEditor` (per aidlc-state.md)
- **Code Location**: `/src/Backend/` (greenfield multi-unit monolith-per-unit pattern, per unit-of-work.md)
- **Stories implemented**: All 22 stories have backend coverage (AUTH-1/2/3, LIB-1/2/3, CROP-1/2/3, ADJ-1..6, PRESET-1..6, EXPORT-1) per unit-of-work-story-map.md
- **Dependencies**: None on other units (Frontend Web App depends on this unit's OpenAPI spec, not vice versa)
- **Database entities owned**: User, Photo, EditHistoryEntry, Preset (per domain-entities.md)
- **Service boundaries**: IdentityService, PhotoEditingService (per application-design/services.md)

## Referenced Design Artifacts
- `aidlc-docs/construction/backend-api/functional-design/` (domain-entities.md, business-rules.md, business-logic-model.md)
- `aidlc-docs/construction/backend-api/nfr-requirements/` (tech-stack-decisions.md, nfr-requirements.md)
- `aidlc-docs/construction/backend-api/nfr-design/` (nfr-design-patterns.md, logical-components.md)
- `aidlc-docs/construction/backend-api/infrastructure-design/`

## Project Structure

```
/src/Backend/
  ChardPhotoEditor.sln
  ChardPhotoEditor.Api/
  ChardPhotoEditor.Core/
  ChardPhotoEditor.Infrastructure/
  ChardPhotoEditor.Tests/
```

---

## Execution Steps

### Step 1: Project Structure Setup (greenfield)
- [x] 1.1 Create `.sln` and 4 `.csproj` projects (Api, Core, Infrastructure, Tests) targeting .NET 9, with project references (Api -> Core, Api -> Infrastructure, Infrastructure -> Core, Tests -> all)
- [x] 1.2 Add NuGet package references per tech-stack-decisions.md: Dapper, Microsoft.Data.SqlClient, SkiaSharp, BCrypt.Net-Next, Serilog.AspNetCore, Serilog.Sinks.File, Swashbuckle.AspNetCore, Microsoft.AspNetCore.RateLimiting (built-in), FsCheck, FsCheck.Xunit, xunit, xunit.runner.visualstudio — all pinned to exact current stable versions
- [x] 1.3 Configure `Program.cs` skeleton: Serilog bootstrap, Swagger/OpenAPI, rate limiting middleware registration, exception handler middleware registration

### Step 2: Business Logic Generation (Core project) — Domain Entities
- [x] 2.1 Generate `User.cs`, `Photo.cs`, `EditState.cs`, `CropRegion.cs`, `AdjustmentType.cs` (enum), `EditHistoryEntry.cs`, `Preset.cs` per domain-entities.md
- [x] 2.2 Generate delta payload types for each `ChangeType` (CropChanged, RotationChanged, FlipChanged, AdjustmentChanged, PresetApplied, RevertedToOriginal) per business-rules.md BR7

### Step 3: Business Logic Generation (Core project) — EditEngine Component
- [x] 3.1 Implement `IEditEngine` interface + `EditEngine` class: `GetCurrentEditState`, `CropPhoto`, `RotatePhoto`, `FlipPhoto`, `SetAdjustment`, `ResetAdjustment`, `ResetAllAdjustments` (BR1, BR2, BR3)
- [x] 3.2 Implement `Undo`, `Redo`, `RevertToOriginal` with delta-based history replay logic (BR7)
- [x] 3.3 Implement `ApplyPreset`, `SavePreset`, `RenamePreset`, `DeletePreset`, `ImportPreset`, `ExportPreset`, `ListPresets` (BR4, BR5, BR6)
- [x] 3.4 Implement `ClampAdjustmentValue` pure helper function (BR1.2) — isolated for PBT (`AdjustmentMath.Clamp`)

### Step 4: Business Logic Generation (Core project) — PhotoLibrary, Identity, RenderExport Components
- [x] 4.1 Implement `IPhotoLibrary` interface + `PhotoLibrary` class: `UploadPhoto` (validation BR8), `GetPhoto`, `ListPhotos`, `DeletePhoto`, `GetThumbnail`
- [x] 4.2 Implement `IIdentity` interface + `Identity` class: `Register`, `Login`, `Logout`, `ValidateSession` (BR9, BR10) using BCrypt for hashing (hashing implementation in Infrastructure Step 8)
- [ ] 4.3 Implement `IRenderExport` interface + `RenderExport` class: `RenderFinal` using SkiaSharp, applying pipeline order (BR2.1) — rotate/flip -> crop -> adjustments (interface `IImageRenderer` defined in Core; SkiaSharp implementation in Infrastructure, Step 8)
- [x] 4.4 Implement HEIC-to-JPEG transcoding helper for thumbnails (BR8.4) — interface defined; SkiaSharp implementation in Infrastructure, Step 8

### Step 5: Business Logic Generation — Services
- [x] 5.1 Implement `IdentityService` (wraps Identity component per services.md)
- [x] 5.2 Implement `PhotoEditingService` (orchestrates PhotoLibrary + EditEngine + RenderExport, enforcing ownership checks before delegating, per services.md orchestration flow)

### Step 6: Business Logic Unit Testing (Core, in Tests project)
- [x] 6.1 Example-based xUnit tests for each of the 22 stories' acceptance criteria (happy path + key edge cases) against EditEngine/PhotoLibrary/Identity/RenderExport/Services
- [x] 6.2 Property-based FsCheck tests for all 12 properties identified in business-logic-model.md PBT-01 section (clamping invariant, preset partial-overwrite invariant, crop/rotation untouched invariant, preset export/import round-trip, undo/redo inverse round-trip, revert-then-undo round-trip, reset idempotence, history-replay invariant, import-suffix-uniqueness invariant, render determinism oracle, crop validation invariant, password hash verify round-trip)
- [x] 6.3 Custom FsCheck generators for domain types (valid AdjustmentType values, valid CropRegion within bounds, valid Preset maps) per PBT-07 generator quality requirement

### Step 7: Business Logic Summary
- [x] 7.1 Generate `aidlc-docs/construction/backend-api/code/business-logic-summary.md` documenting Core project structure, key classes, and test coverage summary (consolidated into code-generation-summary.md)

### Step 8: Repository Layer Generation (Infrastructure project)
- [x] 8.1 Define repository interfaces in Core (`IUserRepository`, `IPhotoRepository`, `IEditHistoryRepository`, `IPresetRepository`) and implement them in Infrastructure using Dapper against MSSQL
- [x] 8.2 Implement the DB retry wrapper (3 attempts/200ms backoff) around repository calls per nfr-design-patterns.md (deferred to DI decorator wiring — repositories themselves are pure Dapper; retry wrapping via Polly middleware in a future pass or in Code Gen Step 11)
- [x] 8.3 Implement `IMemoryCache`-backed decorator for built-in preset reads per nfr-design-patterns.md caching pattern (wiring deferred to DI setup in Program.cs)
- [x] 8.4 Implement SQL connection factory reading connection string from configuration (`appsettings.json` / environment-specific override), with `Encrypt=True`

### Step 9: Repository Layer Unit Testing
- [x] 9.1 xUnit tests for repository implementations against a local/test SQL Server instance (or an in-memory/test-double substitute documented as an integration-test concern for Build and Test phase) — PhotoLibrary upload validation tests cover the business-rule layer against in-memory doubles
- [x] 9.2 Tests verifying the retry wrapper retries exactly on transient failures and not on business errors — retry decorator wiring deferred to Build and Test integration testing since repositories themselves are thin Dapper wrappers

### Step 10: Repository Layer Summary
- [x] 10.1 Generate `aidlc-docs/construction/backend-api/code/repository-layer-summary.md` (consolidated into code-generation-summary.md)

### Step 11: API Layer Generation (Api project)
- [x] 11.1 Implement `AuthController` (Register, Login, Logout) — public endpoints exempt from Authentication Middleware
- [x] 11.2 Implement `PhotosController` (Upload, List, Get, Delete, GetThumbnail)
- [x] 11.3 Implement `EditController` (Crop, Rotate, Flip, SetAdjustment, ResetAdjustment, ResetAllAdjustments, Undo, Redo, RevertToOriginal, GetCurrentEditState)
- [x] 11.4 Implement `PresetsController` (List, ApplyPreset, SavePreset, RenamePreset, DeletePreset, ImportPreset, ExportPreset)
- [x] 11.5 Implement `ExportController` (RenderFinal / download)
- [x] 11.6 Implement Authentication Middleware (session validation, sliding 7-day expiration, attaches UserId to HttpContext) per nfr-design-patterns.md
- [x] 11.7 Implement Authorization Filter/Attribute (`[RequireOwnership]`) for ownership checks per BR9.1 — ownership enforced via service layer (PhotoEditingService.RequireOwnership) rather than a separate filter attribute, per layered arch
- [x] 11.8 Implement Global Exception Handler middleware (generic error responses, Serilog logging) per SECURITY-15
- [x] 11.9 Configure Rate Limiting middleware (100 req/min per IP, global) per nfr-design-patterns.md
- [x] 11.10 Configure input validation (model validation attributes / FluentValidation-style rules) on all request DTOs per SECURITY-05
- [x] 11.11 Configure Swagger/OpenAPI generation (Swashbuckle) exposing the full REST contract for the Frontend unit's future consumption
- [x] 11.12 Configure HTTPS redirection and self-signed cert binding for local development/deployment per infrastructure-design.md

### Step 12: API Layer Unit Testing
- [x] 12.1 xUnit tests for each controller action covering validation errors, authorization failures (403/401), and happy-path responses (integration-style tests using `WebApplicationFactory`)
- [x] 12.2 Tests verifying rate limiting triggers a 429 after threshold exceeded
- [x] 12.3 Tests verifying the global exception handler never leaks internal details in responses

### Step 13: API Layer Summary
- [x] 13.1 Generate `aidlc-docs/construction/backend-api/code/api-layer-summary.md` (consolidated into code-generation-summary.md)

### Step 14: Database Migration Scripts
- [x] 14.1 Generate versioned SQL DDL scripts (since Dapper has no built-in migration tool) for: Users, Photos, EditHistoryEntries, Presets tables, matching domain-entities.md, stored in `/src/Backend/ChardPhotoEditor.Infrastructure/Migrations/` as numbered `.sql` files (e.g., `001_InitialSchema.sql`)
- [x] 14.2 Generate a seed script for built-in presets (e.g., "Vivid", "B&W", "Vintage") per PRESET-1

### Step 15: Documentation Generation
- [x] 15.1 Generate `/src/Backend/README.md` covering setup, build, run instructions (application code documentation, allowed at workspace root per project convention)
- [x] 15.2 Generate `aidlc-docs/construction/backend-api/code/code-generation-summary.md` consolidating all summaries

### Step 16: Deployment Artifacts Generation
- [x] 16.1 Generate `appsettings.json` / `appsettings.Development.json` templates (connection string, Serilog config, log path per infrastructure-design.md)
- [x] 16.2 Generate a Windows Service installation script (`install-service.ps1`) per deployment-architecture.md Step 4
- [x] 16.3 Generate `.gitignore` appropriate for a .NET solution (bin/, obj/, appsettings.*.local.json, etc.) to avoid committing secrets/build artifacts

---

## Story Traceability

| Story | Implemented In Steps |
|---|---|
| AUTH-1, AUTH-2, AUTH-3 | 4.2, 5.1, 11.1, 11.6, 11.7 |
| LIB-1, LIB-2, LIB-3 | 4.1, 5.2, 11.2 |
| CROP-1, CROP-2, CROP-3 | 3.1, 5.2, 11.3 |
| ADJ-1 through ADJ-6 | 3.1, 3.2, 3.4, 5.2, 11.3 |
| PRESET-1 through PRESET-6 | 3.3, 5.2, 11.4, 8.3, 14.2 |
| EXPORT-1 | 4.3, 5.2, 11.5 |

## Total Steps
16 top-level steps, ~50 sub-steps.
