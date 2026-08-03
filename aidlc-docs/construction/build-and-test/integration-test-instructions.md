# Integration Test Instructions

## Purpose

Test interactions between the backend API, database, and frontend to ensure all units work together in the running application.

## Prerequisites

- Database fully provisioned (migrations 001–004 executed)
- Backend API running on `https://localhost:5001`
- Frontend dev server running on `http://localhost:5173` (or production build served)

## Setup Integration Test Environment

### 1. Start the Backend API

```powershell
$env:DOTNET_ROLL_FORWARD = "Major"  # if needed
cd src\Backend\ChardPhotoEditor.Api
dotnet run --configuration Release
```

### 2. Start the Frontend (Development Mode)

```powershell
cd src\Frontend
npm.cmd run dev
```

## Integration Test Scenarios

### Scenario 1: Authentication → Photo Upload → Preset Application → Export

1. **Register** a new user via `POST /api/auth/register`
2. **Login** to obtain a session token via `POST /api/auth/login`
3. **Upload** a JPEG photo via `POST /api/photos` (multipart/form-data)
4. **List presets** via `GET /api/presets` — verify 15 built-in presets returned
5. **Apply preset** "Clean Pop" at intensity 75 via `POST /api/edit/{photoId}/preset`
6. **Export** the edited photo via `GET /api/export/{photoId}?format=jpeg&quality=90`
7. **Verify** the exported image is valid JPEG, dimensions match original, and file is non-empty

### Scenario 2: Preset Catalog Integrity

1. `GET /api/presets` returns exactly 15 built-in presets
2. Each preset has a non-empty `name`, valid `adjustmentValues` JSON, and `isBuiltIn = true`
3. No preset contains `PortraitBlur` in its adjustment values
4. Names match the approved catalog: Clean Pop, Bright and Airy, Soft Portrait, Golden Hour, Alpine Crisp, Coastal Cool, Cinematic Teal, Moody Ember, Analog Fade, Vintage Grain, Classic Monochrome, Noir Contrast, Tokyo Neon, Kyoto Quiet, Sakura Pastel

### Scenario 3: Non-Destructive Preset Behavior

1. Upload a photo
2. Set manual adjustments (e.g., Exposure: 15, Contrast: -10)
3. Apply "Tokyo Neon" at intensity 50
4. Verify the returned edit state shows blended values for overlapping adjustments and preserved manual values for non-overlapping ones
5. Set intensity to 0 — all values revert to manual
6. Set intensity to 100 — overlapping values become the preset's target values
7. Remove preset — manual adjustments remain unchanged

### Scenario 4: Browser Preview vs. Server Export Parity

1. Apply "Cinematic Teal" (uses Contrast, Highlights, Shadows, Temperature, Tint, Saturation, Clarity, Dehaze, Vignette, FilmGrain)
2. Export the photo
3. Visually compare the browser preview and the exported file
4. Expected: Direction and overall look match; bounded grain differences are acceptable

### Scenario 5: Undo/Redo Across Preset Changes

1. Upload photo, apply "Golden Hour", change intensity, apply a different preset, undo, undo, redo
2. Verify each undo/redo step restores the correct edit state
3. Verify the edit history API returns the expected sequence

## Manual Execution via Swagger

The API includes Swagger UI at `https://localhost:5001/swagger` for manual request execution.

## Expected Results

| Scenario | Expected Outcome |
|---|---|
| Auth + Upload + Preset + Export | Valid JPEG output with preset applied |
| Catalog Integrity | 15 built-ins, correct names, valid ranges |
| Non-Destructive Behavior | Manual sliders preserved at all intensity levels |
| Preview/Export Parity | Matched direction; bounded grain difference |
| Undo/Redo | Correct state restoration at each step |

## Cleanup

```powershell
# Stop API: Ctrl+C in the API terminal
# Stop Frontend: Ctrl+C in the frontend terminal
# Optionally drop test data:
sqlcmd -S "localhost\SQLEXPRESS" -U sa -P "p@ssw0rd" -Q "DELETE FROM ChardPhotoEditor.dbo.EditHistoryEntries; DELETE FROM ChardPhotoEditor.dbo.Photos; DELETE FROM ChardPhotoEditor.dbo.Sessions; DELETE FROM ChardPhotoEditor.dbo.Users;"
```
