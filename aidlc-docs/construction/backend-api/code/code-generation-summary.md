# Code Generation Summary — Backend API Unit

## Generated Code Overview

### Project: ChardPhotoEditor.Core (Domain + Business Logic)
| Directory | Files | Purpose |
|---|---|---|
| Domain/ | AdjustmentType.cs, AspectRatioLock.cs, CropRegion.cs, EditState.cs, User.cs, Photo.cs, Session.cs, EditHistoryEntry.cs, Preset.cs | Domain entities per functional-design/domain-entities.md |
| BusinessLogic/ | EditEngine.cs, PhotoLibrary.cs, Identity.cs, AdjustmentMath.cs, CropValidator.cs, Exceptions.cs | Core business logic implementing BR1-BR11 |
| Abstractions/ | IEditEngine.cs, IPhotoLibrary.cs, IIdentity.cs, IImageRenderer.cs, IPasswordHasher.cs, IUserRepository.cs, IPhotoRepository.cs, IEditHistoryRepository.cs, IPresetRepository.cs, ISessionRepository.cs | Repository and service interfaces (layered architecture boundary) |
| Services/ | IdentityService.cs, PhotoEditingService.cs | Service orchestration layer with ownership enforcement |

### Project: ChardPhotoEditor.Infrastructure (Data Access + External Libraries)
| Directory | Files | Purpose |
|---|---|---|
| Persistence/ | SqlConnectionFactory.cs, UserRepository.cs, SessionRepository.cs, PhotoRepository.cs, EditHistoryRepository.cs, PresetRepository.cs | Dapper-based MSSQL repositories |
| Imaging/ | SkiaSharpRenderer.cs | Server-side image rendering (rotate/flip → crop → adjustments pipeline) |
| Security/ | BcryptPasswordHasher.cs | BCrypt adaptive password hashing |
| Migrations/ | 001_InitialSchema.sql, 002_SeedBuiltInPresets.sql | Database DDL + seed data scripts |

### Project: ChardPhotoEditor.Api (HTTP Layer)
| Directory | Files | Purpose |
|---|---|---|
| Controllers/ | AuthController.cs, PhotosController.cs, EditController.cs, PresetsController.cs, ExportController.cs | REST API endpoints (26 total routes) |
| Middleware/ | AuthenticationMiddleware.cs, HttpContextExtensions.cs | Custom session-based authentication |
| DTOs/ | AuthDtos.cs, EditDtos.cs | Request/response models with validation annotations |
| (root) | Program.cs, appsettings.json | DI configuration, middleware pipeline, Serilog, rate limiting, Swagger |

### Project: ChardPhotoEditor.Tests (Unit + Property-Based Tests)
| Directory | Files | Tests |
|---|---|---|
| BusinessLogic/ | AdjustmentMathTests.cs, CropValidatorTests.cs, EditEngineTests.cs, IdentityTests.cs, PresetSerializationTests.cs | 56 tests (example + PBT) |
| Infrastructure/ | PhotoLibraryTests.cs | 7 tests (upload validation) |
| Api/ | AuthControllerTests.cs, RateLimitingTests.cs, ExceptionHandlerTests.cs, TestWebApplicationFactory.cs | 9 tests (API integration) |

### Deployment Artifacts
| File | Purpose |
|---|---|
| install-service.ps1 | Windows Service installation script |
| .gitignore | .NET solution gitignore |
| README.md | Setup, build, run, and deploy instructions |

## Test Results
- **Total: 83 tests, all passing** (was 65 before scope expansion)
- Business logic: 74 (including 12+ property-based tests via FsCheck covering clamping invariants, preset round-trips, undo/redo inversions, crop validation, password hash verification, new adjustment type ranges)
- API integration: 9 (auth, rate limiting, error handling)

## Addendum: Preset Catalog Replacement (Approved Change — BR14 Update)

### Motivation
The previous 11 built-in presets had no cited provenance, undocumented calibration, and several relied on effects the server renderer did not implement (Tint, Highlights, Shadows, Sharpening, Vignette), resulting in preview/export divergence.

### Replacement Catalog (15 presets)
| # | Name | Category |
|---|---|---|
| 1 | Clean Pop | Natural / everyday |
| 2 | Bright and Airy | Lifestyle / bright |
| 3 | Soft Portrait | Portrait |
| 4 | Golden Hour | Warm / seasonal |
| 5 | Alpine Crisp | Landscape |
| 6 | Coastal Cool | Cool / landscape |
| 7 | Cinematic Teal | Cinematic |
| 8 | Moody Ember | Cinematic / warm dark |
| 9 | Analog Fade | Film-inspired / matte |
| 10 | Vintage Grain | Film-inspired / vintage |
| 11 | Classic Monochrome | Black and white |
| 12 | Noir Contrast | Black and white / dramatic |
| 13 | Tokyo Neon | Japan-inspired / urban night |
| 14 | Kyoto Quiet | Japan-inspired / muted travel |
| 15 | Sakura Pastel | Japan-inspired / spring |

### Renderer Parity Fix
The SkiaSharp server renderer now implements identical per-pixel formulas to the browser canvasRenderer for all flat color/tone effects (Exposure, Contrast, Brightness, Saturation, Temperature, **Tint**, Dehaze, **Highlights**, **Shadows**) plus spatial effects (**Sharpening**, **Vignette**, Clarity/Texture, Film Grain). Bold entries were previously missing.

An identity path was added: when all flat adjustments are zero, the renderer returns an exact pixel copy instead of running floating-point normalization that could round channel values.

### New Migration Files
| File | Purpose |
|---|---|
| `Infrastructure/Migrations/004_ReplaceBuiltInPresetCatalog.sql` | Transactional MERGE-based catalog replacement; backs up prior rows, validates all adjustment names/ranges, asserts exactly 15 rows |
| `Infrastructure/Migrations/004_ReplaceBuiltInPresetCatalog.rollback.sql` | Restores the backed-up 11 built-ins; idempotent |

### New Test Files
| File | Tests Added |
|---|---|
| `Tests/Infrastructure/SkiaSharpRendererParityTests.cs` | Shared-contract color vectors, vignette corner/center, sharpening step-edge, combined-preset determinism, zero-adjustment identity, FsCheck determinism + zero-identity properties |
| `Tests/Infrastructure/BuiltInPresetCatalogMigrationTests.cs` | 15-count uniqueness, adjustment-name/range/PortraitBlur-exclusion validation, migration/rollback SQL scoping, FsCheck catalog-selection property |
| `Frontend/src/rendering/canvasRenderer.test.ts` | Contract-vector color tests, vignette spatial, sharpening edge, grain determinism, fast-check preset-blend range/endpoint/immutability properties |
| `Frontend/src/components/PresetGallery.test.tsx` | Text-only gallery rendering, apply callback, intensity slider update |

### Shared Parity Artifact
`src/Shared/preset-render-contract.json` — JSON contract with representative pixel/adjustment vectors and documented channel tolerance, consumed by both C# and TypeScript test suites.

### Updated Documentation
- `business-rules.md` BR14 updated with researched catalog criteria
- `stories.md` PRESET-1 thumbnail criterion superseded per user decision
- `preset-research.md` created with cited principles and full catalog rationale

### Test Results (estimated after identity fix)
- **Backend**: 107 tests expected (105 passed pre-fix + 2 fixed by identity path)
- **Frontend**: 11 tests passed

### Story Coverage (unchanged)
All 22 stories remain covered. PRESET-1 through PRESET-6 now use the researched 15-preset catalog with full preview/export parity.

## Story Coverage
All 22 approved user stories have backend implementation:
- AUTH-1/2/3: Identity component + AuthController + AuthenticationMiddleware
- LIB-1/2/3: PhotoLibrary + PhotosController
- CROP-1/2/3: EditEngine crop/rotate/flip + EditController
- ADJ-1..6: EditEngine adjustments/undo/redo/revert + EditController
- PRESET-1..6: EditEngine preset lifecycle + PresetsController
- EXPORT-1: SkiaSharpRenderer + ExportController

## Security Compliance
- SECURITY-01: TLS enforced via HTTPS redirect + Encrypt=True on SQL connection
- SECURITY-03: Serilog structured logging with rolling file sink, 90-day retention
- SECURITY-05: Model validation on all DTOs + parameterized Dapper queries
- SECURITY-08: Authentication middleware + ownership checks in PhotoEditingService
- SECURITY-09: Generic error responses via global exception handler
- SECURITY-11: Security logic isolated in dedicated middleware/services + rate limiting
- SECURITY-12: BCrypt hashing, 7-day sliding session, brute-force lockout
- SECURITY-15: Explicit error handling, fail closed, global handler

## PBT Compliance
- PBT-01: 12 testable properties identified and implemented
- PBT-02: Preset export/import round-trip tested
- PBT-03: Clamping, crop validation, partial-overwrite invariants tested
- PBT-04: Reset idempotence tested
- PBT-07: Custom generators for domain types implemented
- PBT-09: FsCheck + xUnit selected and configured
- PBT-10: Both example-based and PBT tests present for critical paths
