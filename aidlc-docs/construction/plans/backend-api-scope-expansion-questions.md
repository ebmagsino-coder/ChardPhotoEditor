# Backend API — Advanced Adjustments & Presets Scope Expansion Questions

You asked to add advanced adjustments (highlights, vignette, portrait depth, granules, etc.) and advanced presets (Japan vibes, etc.). Some of these already exist, and some need clarification before I update the already-implemented and tested Functional Design / Code Generation.

## Already Implemented
- **Highlights**: already an adjustment type (AdjustmentType.Highlights, range -100..100)
- **Vignette**: already an adjustment type (AdjustmentType.Vignette, range -100..100)

No changes needed for these two — confirming so we don't duplicate them.

## Question 1: New Adjustment Types — Exact List
Beyond Highlights/Vignette (already done), which NEW adjustment types should be added? Please pick the option that best matches, and list any not covered under "Other."

A) Film Grain only (simple grain/noise intensity slider, -100..100 or 0..100) — matches "granules"
B) Film Grain + Clarity/Texture (local contrast enhancement, common in Lightroom-style editors) + Dehaze
C) Film Grain + Clarity/Texture + Dehaze + Split Toning (separate color tint for highlights vs shadows)
X) Other (please list the exact adjustment names you want, after [Answer]: tag below)

[Answer]: X. Film grain but also clarity, texture and dehaze.

## Question 2: "Portrait Depth" — What Effect Do You Actually Want?
This term could mean several very different things technically. Please pick the closest match:

A) Simple background blur simulated via a basic radial/elliptical blur mask that the user manually positions and sizes over the photo (no AI/ML — just a manual "focus point + blur radius" control, cheap to implement with SkiaSharp)
B) Automatic subject/background separation using on-device ML (e.g., a portrait segmentation model) to blur only the detected background — significantly more complex: requires adding an ML inference library/model, new dependencies, and reconsidering the "personal-scale, no heavy infra" NFR decisions made earlier
C) Not actually a blur effect — I meant something else (please describe after [Answer]: tag below)
X) Skip this feature for now — too complex/not essential
X) Other (please describe after [Answer]: tag below)

[Answer]: B

## Question 3: Any Other Specific Adjustments Beyond What's Listed in Q1?
The original request said "etc." — are there other specific adjustment types you have in mind (e.g., noise reduction, lens correction, tone curve)? List them, or confirm none.

A) No, the list in Question 1 covers everything I want
B) Yes, additional ones (please list after [Answer]: tag below)

[Answer]: A

## Question 4: "Japan Vibes" Preset — Visual Direction
To build this preset with concrete adjustment values, what look are you going for?

A) Muted/pastel tones with slightly cooler whites and lower saturation (soft, minimalist Japanese aesthetic — e.g., common in travel photography of Japan)
B) High-contrast, vivid neon tones (cyberpunk/Tokyo-at-night aesthetic)
C) Warm, cherry-blossom-pink tint with soft contrast (sakura/spring aesthetic)
X) Other (please describe the look after [Answer]: tag below)

[Answer]: X. Add multiple presets as you want.

## Question 5: Other Specific Presets Beyond "Japan Vibes"?
The request said "etc." for presets too — any other specific named presets you want built-in (beyond the 5 already seeded: Vivid, B&W, Vintage, Cool, Bright & Airy)?

A) No, just add "Japan Vibes" — that's the only new one
B) Yes, additional named presets (please list after [Answer]: tag below, with a brief description of the look for each)

[Answer]: B. Add matte, and other cinematic and dramatic presets.
