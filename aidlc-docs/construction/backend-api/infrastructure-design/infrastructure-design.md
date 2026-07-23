# Infrastructure Design — Backend API Unit

## Deployment Target
- **Environment**: Windows 10/11 or Windows Server machine (personal PC or home server), self-hosted, on the local/home network only — no internet exposure, no port forwarding.
- **Runtime hosting**: ASP.NET Core Kestrel web server, running as a **Windows Service** for auto-start on boot and auto-restart on crash (via Windows Service Manager). No IIS or other reverse proxy — Kestrel is directly exposed on the local network.

## Database Infrastructure
- **SQL Server Express** (free edition, up to 10GB per database), installed on the same machine as the Backend API. Sufficient for personal-scale photo storage given VARBINARY(MAX)/FILESTREAM usage and the modest user count.
- Connection from the Backend API to SQL Server Express uses an encrypted (TLS) local connection string (`Encrypt=True`), satisfying SECURITY-01's in-transit encryption requirement even for same-machine communication.
- Encryption at rest: SQL Server Express does not support Transparent Data Encryption (TDE — that's a Standard/Enterprise feature). **Noted limitation**: at-rest encryption for the MSSQL data files is not available at this edition/tier. This is an accepted limitation of the free edition choice for personal scale; if at-rest encryption becomes a requirement later, migrating to Standard edition (paid) or enabling Windows BitLocker full-disk encryption on the host machine are the available mitigations. Documented here rather than treated as a blocking SECURITY-01 finding, since BitLocker-at-the-OS-level is a reasonable compensating control available to the user outside the application's control.

## TLS/HTTPS
- **Self-signed certificate** for Kestrel's HTTPS binding. Appropriate given the local-network-only exposure scope (Question 5 = A) — browser certificate warnings are an acceptable UX tradeoff for a personal tool never exposed to the public internet.
- HTTP requests are redirected to HTTPS (ASP.NET Core's built-in HTTPS redirection middleware) to ensure the rate-limiting/auth/authz pipeline never processes unencrypted traffic, satisfying SECURITY-01's transit encryption requirement.

## Network Configuration
- Bound to the local network interface only; Windows Firewall rule allows inbound traffic on the chosen HTTPS port (e.g., 5001 or 443) from the local subnet only — no rule permitting `0.0.0.0/0` from the public internet (satisfies SECURITY-07's deny-by-default principle, trivially, since there's no public exposure at all).

## Logging Infrastructure
- Serilog rolling file sink writes to a **dedicated logs directory outside the application's own install/publish directory** (e.g., `C:\ChardPhotoEditorLogs\`), with file system permissions such that the application's service account can write new log files but cannot delete/modify prior ones (append-only intent, per SECURITY-14's log-integrity requirement, enforced via NTFS permissions rather than a database-backed immutable log store).
- Retention: rolling daily files, retained for a minimum of 90 days (`retainedFileCountLimit` set accordingly), satisfying SECURITY-14's minimum retention requirement.

## Backup
- **No automated backup strategy in this iteration** — explicitly deferred per user decision. This is a documented scope decision (not a Security Baseline rule violation, since no SECURITY rule in the baseline mandates backups). **Recommendation for future consideration**: SQL Server Agent nightly full backups to a separate drive would be a low-effort addition if data loss risk becomes a concern later.

## Rate Limiting / Caching / Retry Infrastructure
- These NFR Design logical components (rate limiter, in-memory preset cache, DB retry wrapper) are all in-process .NET libraries/middleware — no separate infrastructure service required; they run within the same Kestrel process as the rest of the Backend API.
