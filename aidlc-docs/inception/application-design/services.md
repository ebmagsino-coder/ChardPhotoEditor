# Services

Per approved decision, the service layer uses **2 coarse-grained services** rather than one service per component, since PhotoLibrary, EditEngine, and RenderExport are almost always used together within a single photo-editing session.

## IdentityService

**Wraps**: Identity component

**Responsibilities**:
- Orchestrates registration, login, logout, and session validation.
- Acts as the authorization gatekeeper: every other service call passes through session validation (via `ValidateSession`) before proceeding, enforcing SECURITY-08 (deny by default, server-side token validation on every request).

**Consumed by**: API controllers (as authentication middleware/filter) and indirectly by PhotoEditingService (to resolve `userId` from the session for every operation).

## PhotoEditingService

**Wraps/Orchestrates**: PhotoLibrary + EditEngine + RenderExport components

**Responsibilities**:
- **Library operations**: delegate upload, list, get, delete directly to PhotoLibrary.
- **Editing operations**: delegate crop/rotate/flip/adjustment/undo/redo/revert/preset operations directly to EditEngine, always first verifying (via IdentityService) that the requesting user owns the target photo.
- **Export operations**: delegate to RenderExport's `RenderFinal`, after loading the current edit state from EditEngine and the original binary from PhotoLibrary.
- Provides a single orchestration point so API controllers do not need to coordinate three components directly — reduces coupling between the web/API layer and the individual components.

**Consumed by**: API controllers (PhotosController, EditController, PresetsController, ExportController — all route through this one service).

**Example orchestration flow (EXPORT-1)**:
1. Controller calls `PhotoEditingService.ExportPhoto(userId, photoId, format, quality)`.
2. Service verifies ownership via PhotoLibrary/IdentityService.
3. Service loads current edit state via `EditEngine.GetCurrentEditState`.
4. Service loads original binary via `PhotoLibrary.GetPhoto`.
5. Service calls `RenderExport.RenderFinal` with the edit state + original binary + format/quality.
6. Service returns the rendered file bytes to the controller for download.
