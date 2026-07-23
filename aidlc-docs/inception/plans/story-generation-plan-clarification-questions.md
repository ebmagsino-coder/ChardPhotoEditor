# User Stories Planning — Clarification Questions

I detected two ambiguities in your answers to `story-generation-plan.md` that need resolving before I generate stories:

## Ambiguity 1: Undo History Scope (from Question 4)
You chose "step-by-step undo through recent changes, plus revert to original" (B). This raises questions the stories need to answer precisely: how many steps of history, and does it persist across sessions?

### Clarification Question 1
How much undo history should be kept, and how long should it persist?

A) Session-only undo history (cleared when the user closes/leaves the editor), unlimited steps within that session
B) Session-only undo history, limited to the last N steps (e.g., last 10 changes)
C) Persistent undo history saved with the photo (available even after closing and reopening the editor later), unlimited steps
D) Persistent undo history saved with the photo, limited to the last N steps
X) Other (please describe after [Answer]: tag below)

[Answer]: C

## Ambiguity 2: Preset "Merge/Stack" Semantics (from Question 7)
You chose "merges/stacks on top of existing manual adjustments" (B) for applying a preset after manual edits. Adjustment sliders (exposure, contrast, saturation, etc.) are absolute values on a fixed range (e.g., -100 to +100), not deltas — so "stacking" needs a precise numeric rule to avoid ambiguous or out-of-range results.

### Clarification Question 2
When a preset is applied on top of existing manual adjustments, how should each adjustment value be combined?

A) Additive with clamping: new_value = clamp(manual_value + preset_value, min, max) for each adjustment
B) Averaging: new_value = (manual_value + preset_value) / 2 for each adjustment
C) Preset only overrides adjustments it explicitly defines; any adjustment the preset doesn't touch keeps the user's manual value (partial overwrite, not additive)
X) Other (please describe after [Answer]: tag below)

[Answer]: C
