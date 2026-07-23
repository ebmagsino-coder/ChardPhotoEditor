# NFR Requirements Plan — Backend API Unit

**Input**: `functional-design/*`, `requirements.md` (preliminary tech stack recommendation already made there)

## Context

Requirements.md already recommended ASP.NET Core (C#) + MSSQL for the backend, driven by the user's explicit MSSQL preference. This stage confirms/finalizes that choice with concrete versions and library selections, plus fills in concrete performance/reliability/testing NFR targets that Functional Design's business rules depend on (e.g., render performance, PBT framework confirmation).

## Execution Checklist

- [x] Step 1: Confirm backend framework/runtime version (see Question 1) — RESULT: .NET 9
- [x] Step 2: Confirm ORM/data access approach for MSSQL (see Question 2) — RESULT: Dapper
- [x] Step 3: Confirm image processing library (see Question 3) — RESULT: SkiaSharp (MIT licensed, free for all use)
- [x] Step 4: Confirm authentication implementation approach (see Question 4) — RESULT: Custom-built auth
- [x] Step 5: Confirm logging/observability approach (see Question 5, required by SECURITY-03/14) — RESULT: Serilog + rolling local files
- [x] Step 6: Confirm PBT framework (see Question 6) — RESULT: FsCheck + xUnit
- [x] Step 7: Confirm dependency vulnerability scanning approach (see Question 7, required by SECURITY-10) — RESULT: Deferred (documented exception, see audit.md)
- [x] Step 8: Confirm performance targets for server-side render (see Question 8) — RESULT: Under 10 seconds
- [x] Step 9: Generate `nfr-requirements.md`
- [x] Step 10: Generate `tech-stack-decisions.md`
- [x] Step 11: Present for review and approval — APPROVED by user

## Finalized Decisions

- **.NET 9**, Dapper for MSSQL data access, SkiaSharp for image processing (MIT licensed — free for all use including this project).
- **Custom-built authentication**: hand-rolled password hashing (BCrypt.Net or similar adaptive hash) + custom session/token table, rather than ASP.NET Core Identity. This is a deliberate choice giving full control but places full responsibility on us to correctly implement BR10 rules (hashing, sliding expiration, lockout) — flagged as elevated implementation risk to be handled carefully in Code Generation, with explicit unit tests for each SECURITY-12 verification criterion.
- **Serilog** (structured logging) writing to local rolling log files — satisfies SECURITY-03 for this self-hosted deployment without requiring a cloud log aggregation service.
- **FsCheck + xUnit** confirmed as the PBT framework/test runner (per PBT-09).
- **SECURITY-10 (dependency vulnerability scanning) — deferred**: documented, intentional, non-blocking exception. User explicitly chose this given no CI/CD pipeline is set up yet. Logged in audit.md.
- **Server-side render performance target**: under 10 seconds for a typical photo up to 8000x8000px.

---

## Clarifying Questions

### Question 1: Backend Runtime Version
Which .NET version should the Backend API target?

A) .NET 8 (LTS, released Nov 2023, supported through Nov 2026)
B) .NET 9 (latest, released Nov 2024, standard support ~18 months)
C) Not sure — recommend the best choice for a project starting mid-2026
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 2: Data Access / ORM
How should the Backend API talk to MSSQL?

A) Entity Framework Core (EF Core) — full ORM, migrations support, less boilerplate, slight performance overhead vs raw SQL
B) Dapper (micro-ORM) — closer to raw SQL, better performance, more manual mapping/migration work
C) EF Core for most entities, with Dapper for performance-sensitive queries if any arise later
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 3: Server-Side Image Processing Library
Which library should perform server-side rendering (crop/rotate/flip/adjustments) and thumbnail/HEIC transcoding?

A) ImageSharp (SixLabors.ImageSharp) — pure managed C#, actively maintained, commercial license required for commercial use above revenue threshold (free for this personal/non-commercial project)
B) SkiaSharp — bindings to Google's Skia graphics library (same engine behind Chrome/Android), MIT licensed, very fast, slightly more native-dependency footprint
X) Other (please describe after [Answer]: tag below)

[Answer]: X. SkiaSharp if it is free. ImageSharp if SkiaSharp is not free.

### Question 4: Authentication Implementation
How should Identity/session management be implemented?

A) ASP.NET Core Identity (built-in framework, handles password hashing, lockout, etc. out of the box — maps well to BR10 rules already defined)
B) Custom-built auth (hand-rolled password hashing + session table) — more control, more code to secure correctly ourselves
X) Other (please describe after [Answer]: tag below)

[Answer]: B

### Question 5: Logging Approach
What logging framework/approach satisfies SECURITY-03 (structured logging, centralized, no sensitive data)?

A) Built-in `Microsoft.Extensions.Logging` with structured logging (e.g., Serilog as the provider), writing to local rolling log files (appropriate for self-hosted personal-scale deployment — no cloud log aggregation service needed)
B) Built-in `Microsoft.Extensions.Logging` writing only to console/Windows Event Log — simpler, less setup
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 6: Property-Based Testing Framework Confirmation
Functional Design tentatively selected FsCheck (per requirements.md guidance for .NET). Confirm:

A) Yes, use FsCheck with xUnit as the test runner
B) Use FsCheck with NUnit instead
C) Use a different PBT framework (please specify after [Answer]: tag below)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 7: Dependency Vulnerability Scanning
SECURITY-10 requires a dependency vulnerability scanner. Given this is a self-hosted personal project without a CI/CD cloud pipeline necessarily set up yet, how should this be satisfied?

A) Use `dotnet list package --vulnerable` as a documented manual/scheduled check (built into the .NET SDK, no extra tooling needed)
B) Set up a GitHub Actions workflow with Dependabot/CodeQL if the repo will be hosted on GitHub
C) Not applicable / defer — no scanning for now (this would be a documented deviation from SECURITY-10)
X) Other (please describe after [Answer]: tag below)

[Answer]: C

### Question 8: Server-Side Render Performance Target
Requirements.md set client preview at ~200ms. What's an acceptable target for the server-side final export render (BR11, EXPORT-1)?

A) Under 3 seconds for a typical photo (up to 8000x8000px per BR8.3) on modest self-hosted hardware
B) Under 10 seconds — more lenient, acceptable for a personal tool where export isn't a frequent rapid-fire action
X) Other (please describe after [Answer]: tag below)

[Answer]: B
