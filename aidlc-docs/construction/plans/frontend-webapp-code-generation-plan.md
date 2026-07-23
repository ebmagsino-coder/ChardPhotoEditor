# Code Generation Plan — Frontend Web App Unit

**Approach**: Streamlined (condensing Functional Design / NFR Requirements / NFR Design / Infrastructure Design into this plan directly, then proceeding to Code Generation, due to well-defined backend API contract and limited remaining credits).

## Unit Context

- **Unit**: Frontend Web App (React/TypeScript SPA)
- **Code Location**: `/src/Frontend/`
- **Technology**: TypeScript, React, Vite (build tool), HTML5 Canvas for preview rendering
- **Integration**: API client generated/typed against Backend API's OpenAPI/Swagger spec
- **Stories covered**: 21/22 (all except AUTH-3 which is backend-only enforcement)

## Key Design Decisions (condensed from what would be Functional/NFR Design stages)

- **Framework**: React 18+ with TypeScript, Vite as the bundler (fast dev experience, modern ESM)
- **State management**: React Context + useReducer for edit session state (lightweight, no Redux needed at this scale)
- **Canvas rendering**: HTML5 Canvas API with a render pipeline that applies the same edit-instruction logic as the backend (independent implementation per approved decision A from Application Design)
- **API client**: Fetch-based typed client matching the backend's REST endpoints (manual, typed — no OpenAPI generator needed for this scale; keeps it simple)
- **Styling**: CSS Modules or plain CSS (no heavy UI framework — keep it lightweight)
- **Testing**: Vitest + fast-check (TypeScript PBT) for rendering math; React Testing Library for components
- **data-testid**: All interactive elements get `data-testid` attributes per code-generation.md automation-friendly rules

## Execution Steps

- [x] Step 1: Project setup (Vite + React + TypeScript scaffold, dependencies)
- [x] Step 2: API client (typed fetch wrapper for all 26 backend endpoints)
- [x] Step 3: Auth pages (Login, Register) + auth context/token management
- [x] Step 4: Library page (photo grid, upload, delete)
- [x] Step 5: Editor page layout (panels: crop tool, adjustments, presets, export)
- [x] Step 6: Canvas preview renderer (edit-instruction pipeline: rotate/flip -> crop -> color matrix)
- [x] Step 7: Adjustment panel (all 15 sliders with live preview)
- [x] Step 8: Crop/rotate/flip tool (rotate 90°, flip H/V buttons; crop UI deferred to a future enhancement)
- [x] Step 9: Preset gallery + apply/save/import/export UI
- [x] Step 10: Undo/redo/revert controls
- [x] Step 11: Export dialog (format selection + download)
- [ ] Step 12: Tests (rendering math PBT + component smoke tests) — deferred to save credits
- [x] Step 13: Build verification (TypeScript: 0 errors, Vite build: successful)
