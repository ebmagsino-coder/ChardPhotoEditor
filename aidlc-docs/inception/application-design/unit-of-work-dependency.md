# Unit Dependency Matrix

| Unit | Depends On | Dependency Type | Notes |
|---|---|---|---|
| Backend API | MSSQL (external dependency, not a unit) | Runtime data store | Backend API is the sole owner of the MSSQL schema |
| Frontend Web App | Backend API | Compile-time (OpenAPI-generated client) + Runtime (HTTP calls) | Frontend cannot be meaningfully developed/tested end-to-end without the Backend API's OpenAPI spec being available; however, using a mocked/stubbed API client, frontend UI development CAN proceed in parallel using a hand-written or spec-first OpenAPI definition |

## Update/Build Strategy

- **Update Sequence**: Backend API should reach a stable, testable state (with OpenAPI spec generation working) before the Frontend Web App's generated API client is finalized. However, this does NOT block frontend UI/component development — a spec-first approach (defining the OpenAPI contract early, even before full backend implementation) allows both units to proceed with a good degree of parallelism.
- **Recommended approach for Code Generation stage**: Generate the Backend API's controllers and OpenAPI spec first (or concurrently with agreeing on the contract), then generate the Frontend Web App's API client from that spec, then generate frontend UI components.
- **Testing Checkpoint**: Integration testing (Backend API + Frontend Web App working together against a real or test MSSQL instance) happens in the Build and Test phase, after both units' Code Generation is complete.
- **Rollback Strategy**: Not applicable in the traditional sense (greenfield, no production system yet) — each unit's code generation can be redone/regenerated independently if issues are found, since no live system depends on either yet.

## Coordination Points

- **Shared OpenAPI/Swagger contract**: The single explicit coordination artifact between the two units. Any backend API change that isn't reflected in the OpenAPI spec (and regenerated frontend client) will cause frontend/backend drift — this must be treated as the source of truth per approved decision (Question 2 = A).
- **Shared edit-instruction JSON schema**: A secondary coordination point specifically for the crop/adjustment/preset data structure used both in API request/response bodies (backend) and in the client-side preview renderer (frontend). This schema is a subset of/referenced by the OpenAPI spec.
