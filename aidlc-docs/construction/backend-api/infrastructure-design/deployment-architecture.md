# Deployment Architecture — Backend API Unit

## Physical/Logical Layout (textual diagram)

```
[Local/Home Network]
   |
   |  HTTPS (self-signed cert) - LAN traffic only, no internet exposure
   v
[Windows Machine: "PhotoEditor Host"]
   |
   +-- [Backend API - Windows Service]
   |      - Kestrel web server (ASP.NET Core, .NET 9)
   |      - Listens on HTTPS port (e.g., 5001) bound to LAN interface
   |      - Auto-start on boot, auto-restart on crash (Windows Service Manager)
   |      - Middleware pipeline: RateLimiting -> Auth -> [Controller] -> AuthzFilter -> Service -> Repository
   |      - In-memory preset cache (IMemoryCache, in-process)
   |      - Writes structured logs -> C:\ChardPhotoEditorLogs\ (outside app directory)
   |
   +-- [SQL Server Express Instance]
   |      - Same machine, local TCP or named-pipe connection with Encrypt=True
   |      - Hosts ChardPhotoEditor database: Users, Photos (VARBINARY(MAX)), EditHistoryEntries, Presets
   |      - No TDE (Express edition limitation) - optional compensating control: Windows BitLocker on host disk
   |
   +-- [C:\ChardPhotoEditorLogs\]
          - Serilog rolling daily files, 90+ day retention
          - Write-only permissions for the API's service account (no delete)

[Frontend Web App] (separate unit, not yet designed)
   |  will call Backend API's HTTPS endpoint over the same LAN
   v
[Backend API - Windows Service] (as above)
```

## Deployment Process (documented for Build and Test phase)
1. Publish the ASP.NET Core project (`dotnet publish -c Release`).
2. Install/configure SQL Server Express on the host machine; create the `ChardPhotoEditor` database.
3. Run database schema setup (Dapper-based — no EF Core migrations; a versioned SQL script approach will be defined in Code Generation).
4. Register the published app as a Windows Service (e.g., via `sc.exe create` or a publish profile that installs it).
5. Generate/install the self-signed TLS certificate and bind it to the chosen Kestrel HTTPS port.
6. Configure Windows Firewall to allow inbound traffic on that port from the local subnet only.
7. Create the `C:\ChardPhotoEditorLogs\` directory with appropriate NTFS permissions for the service account.
8. Start the Windows Service; verify health via a basic `/health` endpoint (to be added in Code Generation).

## Environments
Given personal scale and solo development, a single environment is used (no separate dev/staging/prod infrastructure) — the same machine serves as the development and "production" (personal-use) environment. This is an accepted simplification consistent with the project's scale and risk profile.
