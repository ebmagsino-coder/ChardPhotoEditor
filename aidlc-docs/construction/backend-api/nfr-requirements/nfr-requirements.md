# NFR Requirements — Backend API Unit

## Performance
- NFR-P1: Server-side final render (`RenderFinal`) completes in under 10 seconds for a typical photo up to 8000x8000px on modest self-hosted hardware (BR11.1).
- NFR-P2: Standard CRUD API endpoints (upload metadata write excluded — covered by P1-adjacent constraints, list/get/delete) respond within 500ms under personal-scale load (a handful of concurrent users).

## Scalability
- NFR-S1: Designed for personal/small-scale usage (a handful of users, per requirements.md) — no auto-scaling, load balancing, or horizontal scaling requirements at this stage.
- NFR-S2: Single-instance deployment is sufficient; no distributed caching or session store needed given custom session table lives in the same MSSQL instance as all other data.

## Availability
- NFR-A1: No formal SLA/uptime target — self-hosted personal tool, best-effort availability acceptable. No failover/disaster-recovery infrastructure required at this stage.

## Security (Security Baseline extension — enforced)
- NFR-SEC1 (SECURITY-01): MSSQL connection uses TLS-encrypted connections; encryption at rest depends on the chosen SQL Server edition's TDE (Transparent Data Encryption) support if available in the self-hosted edition — to be confirmed in Infrastructure Design.
- NFR-SEC2 (SECURITY-03): Serilog structured logging with timestamp, correlation ID, log level, message; no passwords/tokens/PII in logs.
- NFR-SEC3 (SECURITY-05): All API endpoints validate input (type, length/size bounds, format); upload size capped at 25MB/8000x8000px (BR8.2-8.3); parameterized queries via Dapper exclusively (no string-concatenated SQL).
- NFR-SEC4 (SECURITY-08): Every endpoint enforces server-side authorization (session validation + object-level ownership checks per BR9.1); no endpoint trusts client-side hiding.
- NFR-SEC5 (SECURITY-09): Production error responses are generic (no stack traces/internal details); default ASP.NET Core sample/scaffold pages disabled.
- NFR-SEC6 (SECURITY-10): **Deviation accepted** — automated dependency vulnerability scanning deferred (documented exception in audit.md); manual `dotnet list package --vulnerable` recommended periodically.
- NFR-SEC7 (SECURITY-12): Custom auth implementation must satisfy: adaptive password hashing (BCrypt), 7-day sliding session expiration, invalidation on logout, brute-force lockout (5 attempts/15 min), no hardcoded credentials.
- NFR-SEC8 (SECURITY-15): All external calls (DB via Dapper, SkiaSharp image operations, file I/O) wrapped in explicit error handling; fail closed; global exception handler configured at API entry point.

## Reliability
- NFR-R1: All database operations (Dapper) and image processing operations (SkiaSharp) have explicit try/catch with resource cleanup (connections closed, streams disposed) per SECURITY-15/BR11.3.
- NFR-R2: A global error handler middleware catches unhandled exceptions, logs them via Serilog, and returns a generic error response.

## Maintainability & Testability (PBT extension — enforced)
- NFR-M1: FsCheck + xUnit for property-based tests covering the 12 properties identified in Functional Design's PBT-01 analysis.
- NFR-M2: Example-based xUnit tests cover each story's concrete acceptance criteria (per PBT-10 complementary strategy) — PBT is never the sole test for a critical path.
- NFR-M3: Layered architecture (Controllers -> Services -> Repositories) keeps business logic (Core project) testable independent of ASP.NET Core hosting and Dapper/MSSQL specifics where feasible (via repository interfaces).

## Usability (backend-relevant)
- NFR-U1: API error responses use consistent, descriptive (but non-leaking) error codes/messages so the frontend can present clear validation feedback to users (supports FR/story validation-error acceptance criteria across LIB-1, AUTH-1, PRESET-3/5, etc.).
