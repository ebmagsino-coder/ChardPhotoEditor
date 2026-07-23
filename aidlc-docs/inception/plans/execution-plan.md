# Execution Plan

## Detailed Analysis Summary

### Change Impact Assessment
- **User-facing changes**: Yes — this is an entirely new user-facing photo editing application (upload, crop, adjust, preset, export workflows).
- **Structural changes**: Yes — new full-stack architecture from scratch (frontend SPA + backend API + database).
- **Data model changes**: Yes — new data models needed for Users, Photos (binary + metadata), Edit Instructions (crop/adjustments/preset reference), Presets (built-in + custom), and undo/edit-history entries.
- **API changes**: Yes — full set of new REST endpoints (auth, photo CRUD, edit apply/undo/redo/revert, preset CRUD/import/export, export/render).
- **NFR impact**: Yes — Security Baseline extension enabled (auth, authz, input validation, encryption, logging) and Property-Based Testing extension enabled (pure adjustment/transform functions, preset serialization round-trips) both apply broadly.

### Risk Assessment
- **Risk Level**: Medium — greenfield project with well-scoped requirements and stories, but moderate technical complexity (non-destructive edit model, hybrid client/server rendering, persistent undo history, preset merge semantics).
- **Rollback Complexity**: Easy — no existing production system; this is initial development, not a modification to a live system.
- **Testing Complexity**: Moderate — pure transform/adjustment functions and preset serialization are well-suited to property-based testing (per PBT extension); broader integration testing needed for the hybrid client/server render pipeline (client preview must visually match server final render).

## Workflow Visualization

```mermaid
flowchart TD
    Start(["User Request"])

    subgraph INCEPTION["INCEPTION PHASE"]
        WD["Workspace Detection COMPLETED"]
        RA["Requirements Analysis COMPLETED"]
        US["User Stories COMPLETED"]
        WP["Workflow Planning IN PROGRESS"]
        AD["Application Design EXECUTE"]
        UG["Units Generation EXECUTE"]
    end

    subgraph CONSTRUCTION["CONSTRUCTION PHASE - per unit"]
        FD["Functional Design EXECUTE"]
        NFRA["NFR Requirements EXECUTE"]
        NFRD["NFR Design EXECUTE"]
        ID["Infrastructure Design EXECUTE"]
        CG["Code Generation ALWAYS"]
        BT["Build and Test ALWAYS"]
    end

    subgraph OPERATIONS["OPERATIONS PHASE"]
        OPS["Operations PLACEHOLDER"]
    end

    Start --> WD
    WD --> RA
    RA --> US
    US --> WP
    WP --> AD
    AD --> UG
    UG --> FD
    FD --> NFRA
    NFRA --> NFRD
    NFRD --> ID
    ID --> CG
    CG -->|Next Unit| FD
    CG --> BT
    BT -.-> OPS
    BT --> End(["Complete"])

    style WD fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style RA fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style US fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style WP fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style AD fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style UG fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style FD fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style NFRA fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style NFRD fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style ID fill:#FFA726,stroke:#E65100,stroke-width:3px,stroke-dasharray: 5 5,color:#000
    style CG fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style BT fill:#4CAF50,stroke:#1B5E20,stroke-width:3px,color:#fff
    style OPS fill:#BDBDBD,stroke:#424242,stroke-width:2px,stroke-dasharray: 5 5,color:#000
    style INCEPTION fill:#BBDEFB,stroke:#1565C0,stroke-width:3px,color:#000
    style CONSTRUCTION fill:#C8E6C9,stroke:#2E7D32,stroke-width:3px,color:#000
    style OPERATIONS fill:#FFF59D,stroke:#F57F17,stroke-width:3px,color:#000
    style Start fill:#CE93D8,stroke:#6A1B9A,stroke-width:3px,color:#000
    style End fill:#CE93D8,stroke:#6A1B9A,stroke-width:3px,color:#000

    linkStyle default stroke:#333,stroke-width:2px
```

### Text Alternative
```
Phase 1: INCEPTION
- Workspace Detection (COMPLETED)
- Requirements Analysis (COMPLETED)
- User Stories (COMPLETED)
- Workflow Planning (IN PROGRESS)
- Application Design (EXECUTE)
- Units Generation (EXECUTE)

Phase 2: CONSTRUCTION (repeats per unit)
- Functional Design (EXECUTE)
- NFR Requirements (EXECUTE)
- NFR Design (EXECUTE)
- Infrastructure Design (EXECUTE)
- Code Generation (ALWAYS)
- Build and Test (ALWAYS, after all units)

Phase 3: OPERATIONS
- Operations (PLACEHOLDER)
```

## Phases to Execute

### INCEPTION PHASE
- [x] Workspace Detection (COMPLETED)
- [x] Requirements Analysis (COMPLETED)
- [x] User Stories (COMPLETED)
- [x] Workflow Planning (IN PROGRESS - this document)
- [ ] Application Design - **EXECUTE**
  - **Rationale**: Brand-new system needs component identification (Auth, Photo Library, Edit Engine, Preset Manager, Export/Render Service) and service-layer orchestration design before decomposing into units or writing code.
- [ ] Units Generation - **EXECUTE**
  - **Rationale**: Requirements involve new data models, new API surface, and non-trivial business logic (non-destructive edit engine, preset merge semantics, undo history). Given personal scale and single-team development, this is expected to resolve to a small number of units (likely: Backend API unit and Frontend Web App unit, or a single full-stack unit with logical modules) rather than a large microservices decomposition — but the analysis should be explicit rather than assumed.

### CONSTRUCTION PHASE (executed per unit, once units are defined)
- [ ] Functional Design - **EXECUTE**
  - **Rationale**: Complex business logic exists (non-destructive edit application order: rotate/flip -> crop -> adjustments -> preset merge; preset partial-overwrite semantics; undo/redo history model). PBT-01 (property identification) also requires this stage to run to identify testable properties (round-trip preset serialization, idempotence of reset/revert, invariants on adjustment clamping).
- [ ] NFR Requirements - **EXECUTE**
  - **Rationale**: Tech stack needs final confirmation (preliminary: ASP.NET Core/C# + React/TypeScript + MSSQL from requirements.md) plus explicit performance targets (client preview latency) and PBT-09 framework selection (FsCheck for .NET, fast-check for TypeScript).
- [ ] NFR Design - **EXECUTE**
  - **Rationale**: Security Baseline rules (auth hashing, session management, input validation, HTTPS, logging) and PBT patterns need to be incorporated into concrete logical component design before infrastructure/code generation.
- [ ] Infrastructure Design - **EXECUTE**
  - **Rationale**: Even for self-hosted/personal-scale deployment, infrastructure mapping is needed (MSSQL instance setup, file/image storage approach in SQL, Kestrel/IIS hosting, HTTPS/TLS certificate setup per SECURITY-01/SECURITY-07).
- [ ] Code Generation - **EXECUTE (ALWAYS)**
  - **Rationale**: Implementation planning and code generation needed for both backend and frontend.
- [ ] Build and Test - **EXECUTE (ALWAYS)**
  - **Rationale**: Build, unit test (including PBT), and integration test instructions needed across units.

### OPERATIONS PHASE
- [ ] Operations - **PLACEHOLDER**
  - **Rationale**: Future deployment/monitoring workflows; not yet defined by AI-DLC.

## Estimated Timeline
- **Total Stages Remaining**: 6 Inception/Construction stage types (Application Design, Units Generation, then per-unit: Functional Design, NFR Requirements, NFR Design, Infrastructure Design, Code Generation) + Build and Test
- **Estimated Duration**: Not time-boxed; proceeds checkpoint-by-checkpoint with your approval at each stage.

## Success Criteria
- **Primary Goal**: A working, self-hosted, non-destructive photo editor (crop, adjust, preset) with ASP.NET Core + React/TypeScript + MSSQL, satisfying all 22 approved user stories.
- **Key Deliverables**: Application design artifacts, unit definitions, per-unit functional/NFR/infrastructure design, generated backend + frontend code, build/test instructions (including security baseline and PBT compliance).
- **Quality Gates**: Security Baseline compliance (blocking), Property-Based Testing compliance (blocking), all 22 story acceptance criteria implementable and testable.
