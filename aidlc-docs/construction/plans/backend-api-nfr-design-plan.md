# NFR Design Plan — Backend API Unit

**Input**: `nfr-requirements/*`

## Context

Given the personal-scale, single-instance, self-hosted NFR profile (no auto-scaling, no formal SLA, modest load), heavyweight resilience patterns (circuit breakers, distributed caches, message queues) are not warranted. This stage focuses on right-sized patterns: how security controls are structurally organized (middleware/filters), how the custom auth module is isolated, and how errors/logging are wired through the layered architecture.

## Execution Checklist

- [x] Step 1: Confirm resilience approach for external dependencies (see Question 1) — RESULT: simple retry, 3 attempts/200ms backoff
- [x] Step 2: Confirm security pattern implementation structure (see Question 2) — RESULT: middleware + authorization filter/attribute
- [x] Step 3: Confirm rate limiting approach for public endpoints (see Question 3) — RESULT: global 100 req/min per IP via ASP.NET Core RateLimiting middleware
- [x] Step 4: Confirm caching needs (see Question 4) — RESULT: IMemoryCache for built-in presets list
- [x] Step 5: Confirm logical component list (see Question 5) — RESULT: confirmed complete
- [x] Step 6: Generate `nfr-design-patterns.md`
- [x] Step 7: Generate `logical-components.md`
- [x] Step 8: Present for review and approval — APPROVED by user

---

## Clarifying Questions

### Question 1: Resilience Pattern for MSSQL Connectivity
Given personal scale and a single self-hosted MSSQL instance, what resilience pattern (if any) should wrap database calls?

A) Simple retry with fixed backoff (e.g., 3 attempts, 200ms apart) for transient MSSQL connection errors — no circuit breaker (unnecessary complexity for a single-instance, single-consumer database)
B) No retry logic at all — fail immediately and surface a generic error to the client; simplest, acceptable given personal scale and low request volume
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 2: Security Pattern Structure
How should cross-cutting security controls (session validation, authorization, input validation) be structurally applied across all endpoints (SECURITY-11 separation of concerns)?

A) ASP.NET Core middleware pipeline: a custom authentication middleware validates the session token on every request and attaches the current user to the request context; a separate authorization filter/attribute on each controller action checks resource ownership
B) Manual checks written at the start of every controller action (no middleware/filter abstraction) — more explicit but more repetitive/error-prone
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 3: Rate Limiting
SECURITY-11 requires rate limiting/throttling on public-facing endpoints to prevent abuse. Given personal scale, how should this be implemented?

A) Use ASP.NET Core's built-in Rate Limiting middleware (`Microsoft.AspNetCore.RateLimiting`, available since .NET 7) with a simple fixed-window limiter (e.g., 100 requests/minute per IP) applied globally
B) Apply stricter rate limiting only on the login/register endpoints specifically (most abuse-prone), no general API-wide limiting
C) Apply both: general API-wide limiting (Option A) AND stricter limits specifically on login/register
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 4: Caching
Are there any read-heavy operations that would benefit from in-memory caching (e.g., built-in preset list, which rarely changes)?

A) Yes — cache the built-in presets list in memory (`IMemoryCache`) since it's read frequently (every editor session) and changes essentially never (they're seeded/static)
B) No caching needed anywhere — personal scale makes this an unnecessary optimization
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 5: Logical Components Confirmation
Based on all NFR decisions so far, confirm the logical components list is complete: (1) Authentication middleware, (2) Authorization filter/attribute, (3) Rate limiting middleware, (4) Global exception handler middleware, (5) Serilog logging pipeline, (6) In-memory cache for built-in presets (if Q4=A), (7) Dapper-based repositories with simple retry wrapper (if Q1=A). Anything missing?

A) List above is complete — no additions needed
B) Additional components needed (please describe after [Answer]: tag below)
X) Other (please describe after [Answer]: tag below)

[Answer]: A
