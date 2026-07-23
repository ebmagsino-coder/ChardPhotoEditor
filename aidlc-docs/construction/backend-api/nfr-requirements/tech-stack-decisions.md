# Tech Stack Decisions — Backend API Unit

| Concern | Decision | Rationale |
|---|---|---|
| Runtime | .NET 9 | User's explicit choice (latest version as of project start, mid-2026) |
| Web framework | ASP.NET Core Web API | Confirmed from requirements.md; native MSSQL ecosystem fit |
| Data access | Dapper | User's explicit choice — micro-ORM, closer to raw SQL, better performance than full EF Core; requires manual schema/migration management (to be addressed in Infrastructure Design) |
| Database | Microsoft SQL Server (self-hosted, Express/Developer edition) | Confirmed from requirements.md, user's explicit MSSQL preference |
| Image processing | SkiaSharp | User's explicit choice, conditional on MIT licensing being confirmed — verified: SkiaSharp is MIT licensed (free for any use, commercial or personal) |
| Authentication | Custom-built (hand-rolled hashing + session table) | User's explicit choice over ASP.NET Core Identity; requires careful implementation against BR10/SECURITY-12 in Code Generation |
| Password hashing | BCrypt.Net-Next (or equivalent adaptive hash library) | Satisfies SECURITY-12 adaptive hashing requirement within the custom auth approach |
| Logging | Serilog (structured logging) -> local rolling file sink | User's explicit choice; satisfies SECURITY-03 without requiring cloud log aggregation for this self-hosted deployment |
| Property-based testing | FsCheck + xUnit | User's explicit choice; satisfies PBT-09 framework selection requirement |
| Example-based testing | xUnit | Same test runner as PBT for consistency (PBT-10 complementary strategy) |
| Dependency vulnerability scanning | Deferred (documented exception, SECURITY-10) | User's explicit choice; no CI/CD pipeline established yet; `dotnet list package --vulnerable` recommended as manual fallback |
| Project structure | `.sln` with `ChardPhotoEditor.Api`, `ChardPhotoEditor.Core`, `ChardPhotoEditor.Infrastructure`, `ChardPhotoEditor.Tests` | Per unit-of-work.md code organization, Layered architecture (approved in Application Design) |

## Dependency List (preliminary, to be pinned to exact versions in Code Generation)
- `Microsoft.AspNetCore.App` (framework reference, .NET 9)
- `Dapper`
- `Microsoft.Data.SqlClient`
- `SkiaSharp`
- `BCrypt.Net-Next`
- `Serilog.AspNetCore`, `Serilog.Sinks.File`
- `Swashbuckle.AspNetCore` (OpenAPI/Swagger generation, per unit-of-work-dependency.md coordination point)
- `FsCheck`, `FsCheck.Xunit`
- `xunit`, `xunit.runner.visualstudio`

All dependencies will be pinned to exact versions (not open ranges) in the generated `.csproj` files per general dependency-pinning best practice, satisfying SECURITY-10's pinning requirement even though automated scanning is deferred.

## Addendum: Scope Expansion — Portrait Blur (ML Segmentation) (Approved Change)

| Concern | Decision | Rationale |
|---|---|---|
| ML inference runtime | `Microsoft.ML.OnnxRuntime` | MIT licensed (free for any use, confirmed per user's licensing condition); mature, well-supported ONNX inference for .NET |
| Segmentation model | Pre-trained selfie/portrait segmentation model (MediaPipe Selfie Segmentation, converted to ONNX) | Apache 2.0 licensed (free for any use, confirmed); small model size (~250KB-3MB depending on variant), suitable for CPU inference at personal scale without requiring GPU |
| Model storage | Bundled as a content file in `ChardPhotoEditor.Infrastructure` (e.g., `Models/selfie_segmentation.onnx`), loaded once at startup and cached in memory (singleton `InferenceSession`) | Avoids per-request model reload overhead; consistent with NFR-P1 (10s render budget) |
| Performance impact | Segmentation inference adds CPU time to `RenderFinal` when `PortraitBlur > 0` only — the existing 10-second budget (NFR-P1) is expected to still hold on modest hardware for typical photo sizes, but this is a noted increase in complexity/risk over the original personal-scale profile | Documented deviation from "no heavy infra" NFR framing — accepted by user given free licensing |

### New Dependency
- `Microsoft.ML.OnnxRuntime` (added to `ChardPhotoEditor.Infrastructure`)
