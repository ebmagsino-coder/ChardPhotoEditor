# Build Instructions

## Prerequisites
- **Backend**: .NET 9 SDK (or .NET 10 SDK with `DOTNET_ROLL_FORWARD=Major`)
- **Frontend**: Node.js 20+, npm 10+
- **Database**: SQL Server Express (localhost\SQLEXPRESS) with SQL auth enabled (sa / p@ssw0rd)
- **OS**: Windows 10/11
- **RAM**: 4 GB minimum
- **Disk**: 2 GB free

## Build Steps

### 1. Install Dependencies

```powershell
# Backend — NuGet packages
dotnet restore src\Backend\ChardPhotoEditor.sln

# Frontend — npm packages
cd src\Frontend
npm.cmd install
cd ..\..
```

### 2. Configure Environment (if .NET 9 runtime is missing)

```powershell
# Only needed if your machine has .NET 10 but not .NET 9 runtime:
$env:DOTNET_ROLL_FORWARD = "Major"
```

### 3. Build All Units

```powershell
# Backend (Release configuration)
dotnet build src\Backend\ChardPhotoEditor.sln --configuration Release

# Frontend (Vite production build)
cd src\Frontend
npm.cmd run build
cd ..\..
```

### 4. Verify Build Success

- **Backend**: `Build succeeded. 0 Warning(s) 0 Error(s)` across Core, Infrastructure, Api, and Tests projects
- **Frontend**: Vite outputs `dist/index.html`, CSS bundle, and JS bundle with no errors
- **Artifacts**:
  - `src\Backend\ChardPhotoEditor.Api\bin\Release\net9.0\` — API DLLs and executable
  - `src\Frontend\dist\` — Static web assets

## Database Setup (Fresh Machine — No Existing DB)

Since this is a new laptop with no ChardPhotoEditor database:

### 1. Verify SQL Server Express is Running

```powershell
# Check SQL Server service status
Get-Service -Name "MSSQL`$SQLEXPRESS" | Select-Object Status, Name
# Should show Status: Running
```

### 2. Run All Migrations in Order

Use `sqlcmd` or SSMS to execute each script sequentially:

```powershell
# Migration 001: Create database and tables
sqlcmd -S "localhost\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "src\Backend\ChardPhotoEditor.Infrastructure\Migrations\001_InitialSchema.sql"

# Migration 002: Seed original 5 built-in presets (will be replaced by 004)
sqlcmd -S "localhost\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "src\Backend\ChardPhotoEditor.Infrastructure\Migrations\002_SeedBuiltInPresets.sql"

# Migration 003: Seed advanced presets (will be replaced by 004)
sqlcmd -S "localhost\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "src\Backend\ChardPhotoEditor.Infrastructure\Migrations\003_SeedAdvancedPresets.sql"

# Migration 004: Replace catalog with researched 15-preset set
sqlcmd -S "localhost\SQLEXPRESS" -U sa -P "p@ssw0rd" -i "src\Backend\ChardPhotoEditor.Infrastructure\Migrations\004_ReplaceBuiltInPresetCatalog.sql"
```

### 3. Verify Database

```sql
-- Should return exactly 15 rows
SELECT COUNT(*) AS BuiltInCount FROM ChardPhotoEditor.dbo.Presets WHERE IsBuiltIn = 1;

-- Should list all 15 preset names
SELECT Name FROM ChardPhotoEditor.dbo.Presets WHERE IsBuiltIn = 1 ORDER BY Name;
```

## Run the Application

```powershell
# Start backend API
cd src\Backend\ChardPhotoEditor.Api
dotnet run --configuration Release
# API will start on https://localhost:5001 and http://localhost:5000

# In another terminal — serve frontend (development mode)
cd src\Frontend
npm.cmd run dev
# Frontend will start on http://localhost:5173
```

## Troubleshooting

### SQL Server not found
- **Cause**: SQL Server Express not installed or service not running
- **Solution**: Install SQL Server Express from https://www.microsoft.com/sql-server/sql-server-downloads, enable TCP/IP in SQL Server Configuration Manager, restart the service

### Login failed for user 'sa'
- **Cause**: SA account disabled or password mismatch
- **Solution**: Enable mixed-mode authentication in SSMS → Server Properties → Security; reset SA password to `p@ssw0rd`

### .NET 9 runtime not found
- **Cause**: Only .NET 10 installed
- **Solution**: Set `$env:DOTNET_ROLL_FORWARD = "Major"` before running, or install .NET 9 runtime from https://dotnet.microsoft.com/download/dotnet/9.0

### Frontend npm install fails
- **Cause**: Network or Node version issues
- **Solution**: Verify `node --version` shows 20+; try `npm.cmd cache clean --force` then reinstall
