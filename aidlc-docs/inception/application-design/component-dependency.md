# Component Dependency Matrix

| Component | Depends On | Reason |
|---|---|---|
| Identity | (none) | Self-contained; foundational for all other components |
| PhotoLibrary | Identity | Needs `ValidateSession`/userId to scope uploads and library queries to the owning user |
| EditEngine | Identity, PhotoLibrary | Needs userId for scoping; needs a photo to exist (via PhotoLibrary) before edit state can be created/loaded for it |
| RenderExport | Identity, PhotoLibrary, EditEngine | Needs the original binary (PhotoLibrary) and the current edit instructions (EditEngine) to produce a render; needs userId for authorization |

## Communication Pattern

- **In-process method calls** — since this is a layered-architecture monolith (not microservices, per approved decision and personal/self-hosted scale), all component-to-component and service-to-component communication happens via direct in-process calls (C# interfaces/dependency injection), not network calls or message queues.
- **Frontend <-> Backend**: HTTP/JSON REST API calls from the React/TypeScript frontend to the ASP.NET Core backend. The frontend's client-side preview rendering does NOT call the backend per adjustment change (that would violate the ~200ms live-preview NFR) — it renders locally using the same edit-instruction JSON structure, and only calls the backend when the user explicitly saves an edit step or exports.

## Data Flow Diagram (textual)

```
[Browser: React/TS SPA]
   |  (1) Upload photo (multipart/form-data)
   v
[IdentityService] --validates session--> [PhotoEditingService]
                                                |
                                                v
                                        [PhotoLibrary] --stores original + thumbnail--> [MSSQL]

[Browser: React/TS SPA]
   |  (2) Adjust slider (local, client-side only)
   v
[Client-side Canvas renderer] --renders locally, no network call-- (live preview)
   |  (3) User "saves" this edit step (debounced or on blur/navigation)
   v
[PhotoEditingService] -> [EditEngine] --appends history entry, updates current EditState--> [MSSQL]

[Browser: React/TS SPA]
   |  (4) Export/Download
   v
[PhotoEditingService] -> [EditEngine].GetCurrentEditState + [PhotoLibrary].GetPhoto (original)
                       -> [RenderExport].RenderFinal --renders server-side--> file bytes
                       -> returned to browser as a download
```

## Dependency Change Notes

- No circular dependencies exist between components.
- EditEngine is the most heavily depended-upon component for editing workflows (by RenderExport) and itself depends on PhotoLibrary — this is expected given EditEngine is the core business-logic component.
- If future scale requirements ever justified splitting into microservices, EditEngine + RenderExport would be the natural candidate for a separate "Editing Service" boundary (they share the edit-instruction data most tightly), while Identity and PhotoLibrary could remain separate services. This is documented for future reference only — not required at current personal scale.
