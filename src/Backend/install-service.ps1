# ChardPhotoEditor - Windows Service Installation Script
# Per deployment-architecture.md Step 4

param(
    [string]$ServiceName = "ChardPhotoEditor",
    [string]$DisplayName = "Chard Photo Editor API",
    [string]$PublishPath = ".\ChardPhotoEditor.Api\bin\Release\net9.0\publish",
    [string]$ExePath = ""
)

if (-not $ExePath) {
    $ExePath = Join-Path $PublishPath "ChardPhotoEditor.Api.exe"
}

Write-Host "=== ChardPhotoEditor Windows Service Installer ===" -ForegroundColor Cyan
Write-Host ""

# Check if running as admin
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "ERROR: This script must be run as Administrator." -ForegroundColor Red
    exit 1
}

# Check if service already exists
$existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
if ($existing) {
    Write-Host "Service '$ServiceName' already exists. Stopping and removing..." -ForegroundColor Yellow
    Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $ServiceName | Out-Null
    Start-Sleep -Seconds 2
}

# Publish the application
Write-Host "Publishing application..." -ForegroundColor Green
dotnet publish ChardPhotoEditor.Api -c Release -o $PublishPath
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Publish failed." -ForegroundColor Red
    exit 1
}

# Create the Windows Service
Write-Host "Creating Windows Service..." -ForegroundColor Green
sc.exe create $ServiceName binPath= "$ExePath" start= auto DisplayName= "$DisplayName"
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Service creation failed." -ForegroundColor Red
    exit 1
}

# Configure service recovery (restart on failure)
sc.exe failure $ServiceName reset= 86400 actions= restart/5000/restart/10000/restart/30000

# Create logs directory if it doesn't exist
$logsDir = "C:\ChardPhotoEditorLogs"
if (-not (Test-Path $logsDir)) {
    New-Item -ItemType Directory -Path $logsDir -Force | Out-Null
    Write-Host "Created logs directory: $logsDir" -ForegroundColor Green
}

Write-Host ""
Write-Host "=== Installation Complete ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Ensure SQL Server is accessible and the database is created (run migration scripts)"
Write-Host "  2. Configure a self-signed TLS certificate for HTTPS"
Write-Host "  3. Start the service: Start-Service $ServiceName"
Write-Host "  4. Verify health: https://localhost:5001/swagger"
Write-Host ""
