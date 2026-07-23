# Units of Work

## Unit 1: Backend API

**Type**: Independently deployable service (ASP.NET Core Web API)

**Responsibilities**:
- Hosts all 4 application components: Identity, PhotoLibrary, EditEngine, RenderExport.
- Hosts both services: IdentityService, PhotoEditingService.
- Owns all MSSQL data access (users, photos, edit history, presets).
- Exposes a REST API, documented via an auto-generated OpenAPI/Swagger specification.
- Enforces all Security Baseline rules server-side (auth, authz, input validation, encryption, logging, rate limiting).
- Performs server-side final rendering for export (RenderExport.RenderFinal).

**Code Organization** (greenfield, per approved decision):
```
/src/Backend/
  ChardPhotoEditor.sln
  ChardPhotoEditor.Api/            (Controllers, Program.cs, middleware, OpenAPI config)
  ChardPhotoEditor.Core/           (Domain models, component interfaces, business logic: Identity, PhotoLibrary, EditEngine, RenderExport)
  ChardPhotoEditor.Infrastructure/ (EF Core / SqlClient data access, MSSQL repositories, image processing library integration)
  ChardPhotoEditor.Tests/          (Unit tests, property-based tests via FsCheck)
```

**Technology**: C# / .NET 8, ASP.NET Core Web API, Entity Framework Core (or Microsoft.Data.SqlClient) against MSSQL, ImageSharp or SkiaSharp for server-side image processing, ASP.NET Core Identity (or custom) for auth, FsCheck for property-based testing.

## Unit 2: Frontend Web App

**Type**: Independently deployable static SPA (served separately or alongside the backend, per Infrastructure Design decision later)

**Responsibilities**:
- All UI: login/register forms, photo library grid, crop tool, adjustment panel, preset gallery, export dialog.
- Client-side live preview rendering (Canvas-based), implementing the same edit-instruction schema independently from the backend's renderer.
- API client generated/typed against the backend's OpenAPI specification.
- Local (client-side) state management for in-progress edits before they are saved to the backend.

**Code Organization** (greenfield, per approved decision):
```
/src/Frontend/
  package.json
  src/
    components/     (React components: CropTool, AdjustmentPanel, PresetGallery, LibraryGrid, ExportDialog, etc.)
    api/            (generated API client from OpenAPI spec)
    rendering/      (Canvas-based client-side preview renderer implementing the edit-instruction schema)
    state/          (edit session state management)
    pages/          (route-level pages: Login, Register, Library, Editor)
```

**Technology**: TypeScript, React, HTML5 Canvas API (with a library such as Konva.js or Fabric.js for crop/transform interactions), an OpenAPI client generator (e.g., openapi-typescript-codegen), fast-check for property-based testing.

## Rationale for 2-Unit Split

Per approved decision (Question 1 = A), the split follows the natural frontend/backend deployment boundary rather than further decomposing by component (which would be premature for a personal-scale, solo-developer, monolithic-backend application). Both units are developed by the same person but can be built, tested, and (per Infrastructure Design, later) potentially deployed somewhat independently, coordinated by the shared OpenAPI contract.
