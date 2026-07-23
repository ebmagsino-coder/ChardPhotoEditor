# ChardPhotoEditor — Backend API

A self-hosted ASP.NET Core Web API for the ChardPhotoEditor non-destructive photo editing application.

## Tech Stack

- **.NET 9** / ASP.NET Core Web API
- **Dapper** for MSSQL data access
- **SkiaSharp** for server-side image rendering (crop/rotate/flip/adjustments)
- **BCrypt.Net-Next** for password hashing
- **Serilog** for structured logging
- **FsCheck + xUnit** for property-based and unit testing
- **Swashbuckle** for OpenAPI/Swagger documentation

## Project Structure

```
ChardPhotoEditor.sln
├── ChardPhotoEditor.Api/            # Controllers, middleware, DTOs, Program.cs
├── ChardPhotoEditor.Core/           # Domain models, business logic, service interfaces
├── ChardPhotoEditor.Infrastructure/ # Dapper repositories, SkiaSharp renderer, BCrypt hasher
└── ChardPhotoEditor.Tests/          # Unit + property-based tests
```

## Prerequisites

- .NET 9 SDK
- SQL Server Express (local instance)
- (Optional) sqlcmd for running migration scripts

## Setup

### 1. Database Setup

Run the migration scripts against your SQL Server instance:

```powershell
sqlcmd -S "TECHNOLOGY02\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "ChardPhotoEditor.Infrastructure\Migrations\001_InitialSchema.sql" -C
sqlcmd -S "TECHNOLOGY02\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "ChardPhotoEditor.Infrastructure\Migrations\002_SeedBuiltInPresets.sql" -C
```

### 2. Configure Connection String

Edit `ChardPhotoEditor.Api/appsettings.json` and update the `DefaultConnection` if your SQL Server instance differs.

### 3. Build and Run

```powershell
cd src\Backend
dotnet restore
dotnet build
dotnet run --project ChardPhotoEditor.Api
```

The API will start at `https://localhost:5001` (or the configured port). Swagger UI available at `/swagger`.

### 4. Run Tests

```powershell
dotnet test
```

## API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | /api/auth/register | Register a new account |
| POST | /api/auth/login | Log in (returns Bearer token) |
| POST | /api/auth/logout | Log out (invalidate session) |
| POST | /api/photos/upload | Upload a photo (multipart) |
| GET | /api/photos | List user's photos |
| GET | /api/photos/{id} | Get photo metadata |
| GET | /api/photos/{id}/thumbnail | Get thumbnail image |
| DELETE | /api/photos/{id} | Delete a photo |
| GET | /api/photos/{id}/edit/state | Get current edit state |
| POST | /api/photos/{id}/edit/crop | Apply crop |
| POST | /api/photos/{id}/edit/rotate | Apply rotation |
| POST | /api/photos/{id}/edit/flip | Apply flip |
| POST | /api/photos/{id}/edit/adjust | Set an adjustment |
| POST | /api/photos/{id}/edit/adjust/reset | Reset one adjustment |
| POST | /api/photos/{id}/edit/adjust/reset-all | Reset all adjustments |
| POST | /api/photos/{id}/edit/undo | Undo last change |
| POST | /api/photos/{id}/edit/redo | Redo last undone change |
| POST | /api/photos/{id}/edit/revert | Revert to original |
| POST | /api/photos/{id}/edit/apply-preset | Apply a preset |
| POST | /api/photos/{id}/presets/save | Save current state as preset |
| GET | /api/presets | List all visible presets |
| PUT | /api/presets/{id}/rename | Rename a custom preset |
| DELETE | /api/presets/{id} | Delete a custom preset |
| POST | /api/presets/import | Import a preset file |
| GET | /api/presets/{id}/export | Export a preset file |
| POST | /api/photos/{id}/export | Export/download edited photo |

All endpoints except register/login require a `Authorization: Bearer {token}` header.

## Deployment (Windows Service)

Run `install-service.ps1` as Administrator — see the script for details.
