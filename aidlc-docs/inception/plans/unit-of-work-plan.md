# Unit of Work Plan

**Input**: `aidlc-docs/inception/requirements/requirements.md`, `aidlc-docs/inception/user-stories/stories.md`, `aidlc-docs/inception/application-design/application-design.md`

## Context

This is a greenfield, personal-scale, self-hosted application with a single approved architecture: 4 components (Identity, PhotoLibrary, EditEngine, RenderExport), 2 services (IdentityService, PhotoEditingService), layered backend architecture, ASP.NET Core (C#) backend + React/TypeScript frontend + MSSQL. There is a single developer/team context (no evidence of multiple teams), and personal scale (a handful of users). Given this, a large multi-unit microservices decomposition is not warranted — the question is really how to split work between backend and frontend, and whether that split should be modeled as 1 or 2 units.

## Execution Checklist

- [x] Step 1: Confirm story grouping / unit boundary strategy (see Question 1) — RESULT: 2 units (Backend API, Frontend Web App)
- [x] Step 2: Confirm inter-unit dependency/integration approach (see Question 2) — RESULT: Shared OpenAPI/Swagger spec
- [x] Step 3: Confirm team/ownership context (see Question 3) — RESULT: Single/solo developer
- [x] Step 4: Confirm greenfield code organization / directory structure (see Question 4) — RESULT: `/src/Backend` + `/src/Frontend`, formal .NET solution (.sln)
- [x] Step 5: Generate `aidlc-docs/inception/application-design/unit-of-work.md`
- [x] Step 6: Generate `aidlc-docs/inception/application-design/unit-of-work-dependency.md`
- [x] Step 7: Generate `aidlc-docs/inception/application-design/unit-of-work-story-map.md`
- [x] Step 8: Validate unit boundaries and confirm all 22 stories are assigned — 22/22 confirmed, no gaps
- [x] Step 9: Present for review and approval — APPROVED by user

## Finalized Decisions

- **Units (2 total)**: Backend API (ASP.NET Core — all 4 components, 2 services, MSSQL data access) and Frontend Web App (React/TypeScript SPA — UI, client-side preview rendering, API client).
- **Integration contract**: Backend exposes an OpenAPI/Swagger specification (auto-generated from ASP.NET Core controllers via Swashbuckle or similar); frontend generates/types its API client against this spec to keep both sides in sync.
- **Ownership**: Single/solo developer across the full stack — no team-boundary constraints needed for unit definitions.
- **Code organization**: Single repo. `/src/Backend` (ASP.NET Core solution with `.sln`, following standard .NET project conventions — e.g., `ChardPhotoEditor.Api`, `ChardPhotoEditor.Core`, `ChardPhotoEditor.Infrastructure` projects) and `/src/Frontend` (React/TypeScript app, e.g., Vite or CRA-based).

---

## Clarifying Questions

### Question 1: Unit Boundary Strategy
Given the approved layered, monolithic architecture (in-process backend, separate frontend SPA), how should the system be split into units of work for development/generation purposes?

A) 2 units: **Backend API** (ASP.NET Core: Identity, PhotoLibrary, EditEngine, RenderExport, all 4 components + 2 services + MSSQL data access) and **Frontend Web App** (React/TypeScript: UI, client-side preview rendering, API client) — split along the frontend/backend deployment boundary
B) 1 unit: a single **Full-Stack Application** unit containing both backend and frontend code, since this is a small personal-scale project developed/deployed together and doesn't need independent versioning or deployment
C) 3 units: split further into **Backend API**, **Frontend Web App**, and a separate **Database/Migrations** unit for MSSQL schema management
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 2: Inter-Unit Integration Approach
If units are split (frontend/backend), how should integration between them be defined and verified?

A) A shared OpenAPI/Swagger specification (generated from the backend) defines the REST contract; frontend is generated/typed against it
B) A manually maintained API contract document (markdown) describing endpoints, request/response shapes; no auto-generation
C) Not applicable — chose Option B (single full-stack unit) in Question 1, so this question doesn't apply
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 3: Team/Ownership Context
Is this being developed by a single person/AI-assisted solo developer, or will multiple people/teams work on different parts?

A) Single developer (or AI-assisted solo developer) working across the whole stack — no team ownership boundaries needed
B) Multiple people, with a rough frontend/backend split in ownership
X) Other (please describe after [Answer]: tag below)

[Answer]: A

### Question 4: Greenfield Code Organization
Since this is greenfield, how should the repository be organized at the top level?

A) Single repo, two top-level folders: `/backend` (ASP.NET Core solution) and `/frontend` (React app)
B) Single repo, ASP.NET Core project serving the React app as static files from `wwwroot` after build (single deployable unit, tighter integration)
C) Single repo, `/src/Backend` and `/src/Frontend` following a more formal solution structure (matches typical .NET solution conventions with a `.sln` file)
X) Other (please describe after [Answer]: tag below)

[Answer]: C
