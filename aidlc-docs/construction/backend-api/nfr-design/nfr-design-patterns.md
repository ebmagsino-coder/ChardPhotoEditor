# NFR Design Patterns — Backend API Unit

## Resilience Pattern: Database Retry
- All Dapper-based repository calls to MSSQL are wrapped with a simple retry policy: up to 3 attempts, 200ms fixed delay between attempts, retrying only on transient connection-level exceptions (timeouts, transient network errors) — not on business/validation errors.
- No circuit breaker — unwarranted complexity for a single-instance, single-consumer database at personal scale.
- Implementation approach: a small retry helper/decorator wrapping repository calls (e.g., using `Polly`'s simple retry policy, or a minimal custom retry loop given the small scope) — exact implementation choice finalized in Code Generation.

## Security Pattern: Middleware + Filter Pipeline (SECURITY-08, SECURITY-11)
- **Authentication Middleware**: runs early in the ASP.NET Core pipeline on every request. Reads the session token (from cookie or Authorization header, per Code Generation decision), validates it against the custom session table (including sliding 7-day expiration check), and attaches the resolved `UserId` to `HttpContext` for downstream use. Requests without a valid session are short-circuited with 401 Unauthorized (except explicitly public endpoints: register, login).
- **Authorization Filter/Attribute**: applied per-controller-action (e.g., `[RequireOwnership]` custom attribute or explicit service-layer check) that verifies the resolved `UserId` owns the `PhotoId`/`PresetId` referenced in the request, per BR9.1. This keeps ownership-check logic in one reusable place rather than duplicated in every action.
- This satisfies SECURITY-11's separation of concerns: security-critical logic (session validation, ownership checks) lives in dedicated, reusable middleware/filters — not scattered inline across business logic.

## Rate Limiting Pattern (SECURITY-11)
- ASP.NET Core's built-in `Microsoft.AspNetCore.RateLimiting` middleware, configured with a global fixed-window limiter: 100 requests/minute per client IP, applied to all endpoints.
- Combined with BR10.3's account-level login lockout (5 failed attempts/15 min), this gives **defense in depth** on the most abuse-prone endpoints (login/register get both IP-level rate limiting AND account-level lockout), without needing a separate stricter per-endpoint rate limit tier.

## Caching Pattern
- `IMemoryCache` (in-process, no distributed cache needed at this scale) caches the built-in presets list (read-only, effectively static/seeded data) with a long or infinite expiration (invalidated only on application restart, since built-in presets never change at runtime per BR5.3's read-only rule).
- No caching for user-specific data (photos, custom presets, edit history) — these are correctness-sensitive and change frequently; caching them would add complexity and staleness risk disproportionate to the personal-scale benefit.

## Error Handling Pattern (SECURITY-15)
- A global exception-handling middleware (ASP.NET Core's `IExceptionHandler` or exception-handling middleware) catches any unhandled exception, logs full details via Serilog (server-side only), and returns a generic, non-leaking error response to the client.
- All repository (Dapper) and image-processing (SkiaSharp) calls use explicit try/catch/finally (or `using` for disposables) to guarantee resource cleanup (connections, streams) even on failure — fail closed, never fail open.

## Logging Pattern (SECURITY-03)
- Serilog configured as the `Microsoft.Extensions.Logging` provider, writing structured logs (timestamp, correlation/request ID via ASP.NET Core's built-in trace identifier, log level, message) to local rolling log files.
- A logging enricher/filter excludes password fields and session tokens from ever being logged (even at Debug level) — enforced by never passing raw credential objects to log statements, only sanitized DTOs.
