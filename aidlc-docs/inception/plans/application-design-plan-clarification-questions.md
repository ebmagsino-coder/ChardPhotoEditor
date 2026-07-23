# Application Design Planning — Clarification Question

I detected a contradiction between two of your answers in `application-design-plan.md` that needs resolving before I generate the design artifacts.

## Contradiction: Preset Component vs Preset Service
- **Question 1** you answered **C**: merge PresetCatalog into EditEngine, resulting in only 4 components total (Identity, PhotoLibrary, EditEngine, RenderExport) — no separate Preset component.
- **Question 3** you answered **B**, whose text explicitly describes "...plus a separate **PresetService** and IdentityService" — implying a dedicated service specifically for preset operations.

These aren't necessarily incompatible (a service can orchestrate a subset of a component's methods without that subset being its own component), but I need you to confirm the exact intent so `services.md` and `component-methods.md` are drawn correctly.

### Clarification Question 1
Given that presets are merged into the EditEngine component (Q1=C), what should the service layer look like?

A) Keep a separate **PresetService** anyway — it orchestrates only the preset-related methods that live inside the EditEngine component (built-in/custom preset CRUD, import/export), while **PhotoEditingService** orchestrates the rest of EditEngine (crop, adjustments, undo/redo) plus PhotoLibrary and RenderExport. Two services share one component's methods.
B) Drop the separate PresetService — fold preset orchestration into **PhotoEditingService** as well, so there are exactly 3 services total: PhotoEditingService (Photo + Edit + Presets + Render), PresetService removed, IdentityService unchanged.
C) Reconsider Q1 — actually keep PresetCatalog as its own separate component after all (revert to the original 5-component proposal), so PresetService cleanly maps 1:1 to its own component.
X) Other (please describe after [Answer]: tag below)

[Answer]: B
