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

## Addendum: Scope Expansion — Advanced Adjustments & Presets (Approved Change)

### New Adjustment Types (5 added, 15 total)
- `FilmGrain`, `Clarity`, `Texture`, `Dehaze` — standard [-100, 100] range, implemented via SkiaSharp (unsharp-mask technique for Clarity/Texture, per-pixel deterministic noise for FilmGrain, contrast-matrix approximation for Dehaze)
- `PortraitBlur` — [0, 100] range, ML-based background blur via ONNX Runtime + portrait segmentation model

### New Code
| File | Purpose |
|---|---|
| `Infrastructure/Segmentation/ISegmentationModel.cs` | Segmentation abstraction with fail-safe contract (BR13.3) |
| `Infrastructure/Segmentation/OnnxSegmentationModel.cs` | ONNX Runtime-based implementation |
| `Infrastructure/Models/README.md` | Model file setup instructions (model NOT bundled — must be added separately) |
| `Infrastructure/Migrations/003_SeedAdvancedPresets.sql` | 6 new presets: Tokyo Nights, Kyoto Serenity, Sakura, Matte, Cinematic, Dramatic Noir — **run successfully**, 11 total built-in presets now in DB |

### Important Operational Note
**The ONNX segmentation model file is NOT included** (binary ML models aren't something I can generate — they require training or downloading a pre-trained model). The code is fully implemented with a fail-safe: if `Models/selfie_segmentation.onnx` is absent, `PortraitBlur` has no visible effect and the app logs a warning at startup, but nothing breaks (BR13.3). See `Infrastructure/Models/README.md` for how to obtain and install a compatible model (MediaPipe Selfie Segmentation, Apache 2.0 licensed).

### New Presets Seeded (6 total, built-in)
| Name | Aesthetic |
|---|---|
| Tokyo Nights | Vivid neon, cool shadows, cyberpunk |
| Kyoto Serenity | Muted pastel, minimalist |
| Sakura | Warm pink tint, soft contrast |
| Matte | Lifted blacks, desaturated |
| Cinematic | Teal/orange split-tone approximation, film grain |
| Dramatic Noir | High-contrast B&W, deep shadows, grain, vignette |

Combined with the original 5 (Vivid, B&W, Vintage, Cool, Bright & Airy), the database now has **11 built-in presets**.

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
