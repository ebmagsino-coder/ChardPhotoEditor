# Backend API Functional Design — Clarification Questions

I found 3 issues in your answers that need resolving before I generate the domain model and business rules. Two of these are direct conflicts with the **Security Baseline** extension you opted into during Requirements Analysis (which you set to enforce ALL security rules as blocking constraints) — I can't silently proceed with answers that contradict an extension you explicitly enabled without confirming you want an exception.

## Issue 1: Undefined "Small Tolerance" (Question 5)
You chose crop-must-respect-aspect-ratio "within a small tolerance" (B), but "small tolerance" isn't a number I can implement or write a property-based test against.

### Clarification Question 1
What tolerance should be allowed between the crop box's actual aspect ratio and the selected target aspect ratio?

A) Exact match required (0% tolerance) — the crop box is mathematically locked to the ratio, so this is a non-issue in practice (UI prevents free-form resize when a ratio is active)
B) Allow up to 1% deviation (accounts for floating-point/pixel-rounding only)
C) Allow up to 5% deviation (some visual slack for rounding at various screen sizes)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

## Issue 2: Upload Size Limit Conflicts with Security Baseline (Question 8)
You chose "no hard limit" (C), but this directly conflicts with **SECURITY-05** (Input Validation on All API Parameters), which requires: "Length/size bounds: Enforce maximum lengths on strings, maximum sizes on arrays and payloads" and its verification criterion "Request body size limits are configured at the framework or gateway level." An unlimited upload endpoint is also a denial-of-service risk (a user, or anyone who compromises a session, could upload arbitrarily large files and exhaust disk/memory).

### Clarification Question 2
How would you like to resolve this conflict?

A) Accept a hard limit after all — apply Question 8's Option B: max file size 10 MB, max dimension 4000x4000 pixels (reasonable for casual/hobbyist photos, satisfies SECURITY-05)
B) Accept a hard limit after all — apply Question 8's Option A: max file size 25 MB, max dimension 8000x8000 pixels (more generous, still satisfies SECURITY-05)
C) Explicitly override SECURITY-05 for this endpoint only — document this as an accepted, intentional exception in the audit trail (not recommended; I'll log it as a documented deviation rather than a blocking finding if you choose this)
X) Other (please describe after [Answer]: tag below)

[Answer]: B

## Issue 3: No Session Expiration / No Lockout Conflicts with Security Baseline (Question 9)
You chose no session expiration (until logout) and no login lockout, but this directly conflicts with **SECURITY-12** (Authentication and Credential Management), which requires: "Session management: Sessions MUST have server-side expiration..." and "Brute-force protection: Login endpoints MUST implement account lockout, progressive delays, or CAPTCHA after repeated failures." Without these, a stolen session token or cookie never expires, and an attacker can attempt unlimited password guesses.

### Clarification Question 3
How would you like to resolve this conflict?

A) Accept SECURITY-12 as-is — session expires after 7 days of inactivity (long-lived, low-friction for personal use) with standard brute-force lockout (5 failed attempts / 15 min lockout)
B) Accept SECURITY-12 with a longer but still bounded expiration — session expires after 30 days of inactivity, with the same brute-force lockout as Option A
C) Explicitly override SECURITY-12 for this project — document this as an accepted, intentional exception in the audit trail given the personal/self-hosted, low-threat-model context (not recommended for anything beyond strictly personal use; I'll log it as a documented deviation rather than a blocking finding if you choose this)
X) Other (please describe after [Answer]: tag below)

[Answer]: A
