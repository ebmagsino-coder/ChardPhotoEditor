# Logical Components — Backend API Unit

| Component | Type | Purpose | Applies To |
|---|---|---|---|
| Authentication Middleware | ASP.NET Core middleware | Validates session token, resolves current user, short-circuits unauthenticated requests | All endpoints except Register/Login |
| Authorization Filter/Attribute | ASP.NET Core action filter | Verifies resolved user owns the referenced Photo/Preset resource | All ownership-sensitive endpoints (Photo, EditEngine, custom Preset operations) |
| Rate Limiting Middleware | ASP.NET Core built-in `RateLimiting` middleware | Global 100 req/min per-IP fixed-window limiter | All endpoints |
| Global Exception Handler | ASP.NET Core middleware / `IExceptionHandler` | Catches unhandled exceptions, logs via Serilog, returns generic error response | All endpoints |
| Serilog Logging Pipeline | Logging provider + rolling file sink | Structured, centralized (local file) logging with correlation IDs; excludes sensitive data | Application-wide |
| In-Memory Preset Cache | `IMemoryCache` | Caches built-in (read-only) preset list to avoid repeated DB reads | EditEngine's preset-listing operations |
| Database Retry Wrapper | Repository decorator / Polly retry policy | 3 attempts, 200ms backoff, on transient MSSQL connection errors only | All Dapper-based repository calls |

## Component Interaction Diagram (textual)

```
Incoming HTTP Request
   |
   v
[Rate Limiting Middleware] --429 if exceeded--> (reject)
   |
   v
[Authentication Middleware] --401 if invalid/missing session (except Register/Login)--> (reject)
   |  (attaches UserId to HttpContext)
   v
[Controller Action]
   |
   v
[Authorization Filter/Attribute] --403 if not owner--> (reject)
   |
   v
[PhotoEditingService / IdentityService] (business logic, per application-design/services.md)
   |
   v
[Repository (Dapper) with Retry Wrapper] <--in-memory cache check first, for preset reads--> [In-Memory Preset Cache]
   |
   v
[MSSQL]

(All exceptions at any layer bubble up to:)
[Global Exception Handler] --logs via Serilog, returns generic error--> Response
```

## Notes
- No message queue, no distributed cache, no circuit breaker — all deliberately excluded as unwarranted complexity at personal scale (per NFR-S1/S2 and this stage's approved decisions).
- All 7 logical components map directly to the approved NFR Design Patterns; none introduced without a corresponding pattern rationale.
