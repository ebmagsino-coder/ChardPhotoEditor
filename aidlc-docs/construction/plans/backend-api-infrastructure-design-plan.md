# Infrastructure Design Plan — Backend API Unit

**Input**: `functional-design/*`, `nfr-design/*`, `requirements.md` (self-hosted deployment target, personal scale)

## Context

Requirements.md already established: self-hosted deployment (Option B — self-hosted on-premises/VPS, not cloud-managed), personal scale. This stage maps the 7 logical components (auth middleware, authz filter, rate limiter, exception handler, Serilog, preset cache, DB retry wrapper) plus the MSSQL database and hosting model to concrete self-hosted infrastructure choices.

## Execution Checklist

- [x] Step 1: Confirm hosting environment specifics (see Question 1) — RESULT: Windows machine, Kestrel
- [x] Step 2: Confirm MSSQL edition/hosting (see Question 2) — RESULT: SQL Server Express, same machine
- [x] Step 3: Confirm HTTPS/TLS certificate approach (see Question 3) — RESULT: Self-signed certificate
- [x] Step 4: Confirm reverse proxy / process management (see Question 4) — RESULT: Kestrel direct, Windows Service
- [x] Step 5: Confirm network exposure scope (see Question 5) — RESULT: Local network only
- [x] Step 6: Confirm log file storage location/retention (see Question 6) — RESULT: Dedicated logs folder outside app dir, 90+ day retention
- [x] Step 7: Confirm backup approach for MSSQL data (see Question 7) — RESULT: No backup strategy for this iteration (deliberate scope decision, not a security rule violation)
- [x] Step 8: Generate `infrastructure-design.md`
- [x] Step 9: Generate `deployment-architecture.md`
- [x] Step 10: Present for review and approval — APPROVED by user

---

## Clarifying Questions

### Question 1: Hosting Environment
What OS/environment will host the Backend API?

A) Windows Server or Windows 10/11 machine (personal PC/home server), running the ASP.NET Core app via Kestrel (self-hosted, `dotnet run`/published exe) or as a Windows Service
B) Linux VPS (e.g., Ubuntu), running the ASP.NET Core app via Kestrel as a systemd service
C) Windows machine with IIS as a reverse proxy in front of Kestrel (ASP.NET Core Module)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 2: MSSQL Hosting
Where/how will MSSQL itself be hosted?

A) SQL Server Express (free edition, up to 10GB per database — sufficient for personal scale) installed on the same machine as the Backend API
B) SQL Server Developer edition (free, full features, technically licensed for dev/test not production — acceptable given personal/non-commercial use) on the same machine
C) SQL Server on a separate machine/VM from the Backend API
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 3: HTTPS/TLS Certificate
SECURITY-01/07 require TLS in transit. How should HTTPS be set up for a self-hosted deployment?

A) Self-signed certificate (simplest, but browsers will show warnings; acceptable if only accessed on a local/private network)
B) Let's Encrypt free certificate (requires a real domain name and internet-facing access for the ACME challenge, or DNS challenge if no public exposure)
C) No HTTPS — plain HTTP only, acceptable only if strictly on a trusted local network with no external exposure (this would be a documented deviation from SECURITY-01)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 4: Reverse Proxy / Process Management
Should Kestrel run directly exposed, or behind a reverse proxy, and how should the process be kept running/restarted on crash or reboot?

A) Kestrel directly exposed, run as a Windows Service (auto-restart on crash/reboot via Windows Service Manager) — no reverse proxy needed for personal scale
B) Kestrel behind IIS as a reverse proxy (ASP.NET Core Module handles process management, restart, and can terminate TLS)
C) Kestrel behind Nginx (if Linux) as a reverse proxy, with systemd handling process restart
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 5: Network Exposure Scope
Will this application be accessible only on your local/home network, or exposed to the internet?

A) Local network only (e.g., accessed via home Wi-Fi/LAN, no port forwarding/internet exposure) — simplest and lowest risk
B) Exposed to the internet (e.g., via port forwarding or a VPS with a public IP) so it can be accessed remotely
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 6: Log Storage and Retention
Per SECURITY-14, logs need a retention policy (minimum 90 days) and should not be deletable by the application itself. Where should Serilog's rolling file logs be stored, and what retention?

A) A dedicated logs folder outside the application's own directory (e.g., a separate disk path the app user has write-but-not-delete-others'-logs access to), with Serilog's built-in rolling-file retention set to keep at least 90 days / a generous file count
B) Simple approach: logs folder within the app directory, rolling daily, retained for 90 days via Serilog's `retainedFileCountLimit`
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 7: Database Backup Approach
What backup strategy should be documented for the MSSQL data (photos, edit history, presets, users)?

A) SQL Server Agent scheduled full backup (e.g., nightly) to a local or external drive — standard, built into SQL Server
B) Manual/periodic backups only (no automated schedule) — acceptable given personal/low-stakes data, but riskier
C) No backup strategy needed for this iteration (explicitly deferred)
X) Other (please describe after [Answer]: tag below)

[Answer]: C
