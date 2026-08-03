# Code Generation Change Plan - Preset Quality Improvement

**Status**: Approved - execution in progress
**Affected units**: Backend API and Frontend Web App
**Application code locations**: `src/Backend/` and `src/Frontend/`
**Documentation location**: `aidlc-docs/`
**Plan role**: Single source of truth for this cross-unit Code Generation change request

## Approved Clarification Decisions

- Replace the current built-in catalog with a newly curated, balanced collection of approximately 15 presets.
- Cover clean/natural, portrait, landscape, film, cinematic, monochrome, and Japan-inspired looks.
- Fix server-export and browser-preview fidelity for effects used by presets.
- Keep the preset gallery text-only; visual thumbnails are intentionally excluded from this change.
- Research authoritative public guidance and respected preset categories, then create original ChardPhotoEditor values with citations. Proprietary preset files will not be copied.
- Evaluate quality with representative generated test images, automated range/determinism/parity checks, and documented manual visual review.

## Current-State Findings

- The 11 existing presets have no cited provenance or documented calibration method.
- Existing seed scripts only insert missing records; changing those files would not update the already-provisioned database.
- Non-destructive preset intensity blending is correctly implemented on the backend and frontend and must remain unchanged.
- The browser preview implements effects that server export currently omits, including tint, highlights, shadows, sharpening, and vignette. Presets using those effects therefore cannot export faithfully.
- The frontend already includes Vitest and fast-check, but its deferred preset/rendering tests have not been generated.

## Risk and Reversibility

Applying the catalog migration will update existing built-in preset rows and add replacement rows in the local development database. Photos that reference a built-in preset may render with the new catalog definition after migration. To control this risk:

- The migration will run in a SQL transaction.
- A rollback script will restore the prior 11 definitions and remove only the newly introduced built-ins.
- Stable identifiers will be preserved where practical.
- The migration will target only the configured local development SQL Server instance; no production database action is authorized by this plan.
- The application will be restarted after migration so cached built-in preset data cannot remain stale.

## Execution Steps

### Step 1: Research authoritative preset practices and visual styles
- [x] 1.1 Review authoritative public photography/editing guidance for tone, color balance, monochrome, film, cinematic, portrait, landscape, and Japan-inspired looks.
- [x] 1.2 Review well-regarded public preset category collections for naming and category coverage without copying proprietary preset files or protected parameter definitions.
- [x] 1.3 Record source links, publication/owner, the applicable visual principle, and how it is translated into original ChardPhotoEditor settings.
- [x] 1.4 Create `aidlc-docs/construction/preset-improvement/preset-research.md` with visible citations and a licensing-compliance note stating that source content was rephrased and proprietary preset assets were not reproduced.

### Step 2: Design the replacement 15-preset catalog
- [x] 2.1 Define approximately 15 uniquely named built-in presets with balanced category coverage.
- [x] 2.2 Assign original adjustment maps using only supported adjustment types and documented ranges.
- [x] 2.3 Keep each preset selective: omit settings that do not contribute to its intended look.
- [x] 2.4 Exclude `PortraitBlur` from built-in presets because it is subject-dependent.
- [x] 2.5 Avoid destructive extremes except where intrinsic to the look, such as full desaturation for monochrome.
- [x] 2.6 Document each preset's intent, suitable photo types, and adjustment rationale in the research artifact.

### Step 3: Amend functional and story documentation
- [x] 3.1 Update BR14 in `business-rules.md` with the researched catalog quality criteria and final catalog inventory.
- [x] 3.2 Record that PRESET-1's visual-thumbnail acceptance criterion is superseded for this iteration by the user's explicit text-only-gallery decision.
- [x] 3.3 Preserve BR15 non-destructive blending and the 0-100 intensity model without behavioral changes.
- [x] 3.4 Update the backend code-generation summary with the final catalog and renderer parity behavior.

### Step 4: Implement a reversible catalog migration
- [x] 4.1 Create migration `004_ReplaceBuiltInPresetCatalog.sql` using deterministic identifiers and a transaction-safe upsert strategy.
- [x] 4.2 Ensure the resulting built-in catalog contains exactly the approved replacement definitions while never modifying custom user presets.
- [x] 4.3 Create `004_ReplaceBuiltInPresetCatalog.rollback.sql` to restore the prior 11 built-ins and remove only new rows introduced by migration 004.
- [x] 4.4 Make both forward and rollback scripts idempotent and safe to rerun.
- [x] 4.5 Validate every stored adjustment name and value before database execution.

### Step 5: Fix backend render fidelity for preset-used effects
- [x] 5.1 Implement server-side tint behavior aligned with the browser formula.
- [x] 5.2 Implement luminance-gated highlights and shadows aligned with the browser formula.
- [x] 5.3 Implement sharpening aligned with the browser's edge-enhancement behavior.
- [x] 5.4 Implement vignette aligned with the browser's radial falloff behavior.
- [x] 5.5 Review temperature, exposure, contrast, brightness, saturation, dehaze, clarity, texture, and film-grain formulas for documented preview/export equivalence or bounded visual tolerance.
- [x] 5.6 Correct bitmap ownership/disposal paths so the expanded renderer does not double-dispose or leak intermediate images.
- [x] 5.7 Preserve deterministic output for identical image, edit-state, preset, and intensity inputs.

### Step 6: Add shared parity vectors and frontend tests
- [x] 6.1 Create a shared JSON contract containing representative pixel/tone cases, adjustment maps, preset intensities, and expected bounded outcomes.
- [x] 6.2 Refactor only the minimum frontend rendering math needed to make pure color/effect functions testable without changing visible behavior.
- [x] 6.3 Add example-based Vitest tests for zero/full/partial preset intensity, omitted adjustments, catalog selection, and representative render vectors.
- [x] 6.4 Add fast-check properties for range preservation, blend bounds, zero/full intensity endpoints, input immutability, and deterministic rendering math.
- [x] 6.5 Keep the existing text-only preset gallery and stable `data-testid` values.

### Step 7: Add backend example-based and property-based tests
- [x] 7.1 Add catalog tests asserting exact built-in count, unique identifiers/names, valid adjustment types, in-range values, and no `PortraitBlur` defaults.
- [x] 7.2 Add renderer tests for tint, highlights, shadows, sharpening, vignette, and combined preset effects using generated gradient/color-patch images.
- [x] 7.3 Add cross-implementation contract tests using the shared parity vectors and documented tolerances.
- [x] 7.4 Add FsCheck properties for output channel bounds, determinism, zero-effect identity, catalog validity, and non-mutation of input state.
- [x] 7.5 Retain existing PresetBlend tests proving that presets do not mutate manual adjustments.

### Step 8: Execute migration and validate all affected units
- [x] 8.1 Build the backend solution and run the complete xUnit/FsCheck suite with reproducible failure seeds.
- [x] 8.2 Run frontend Vitest/fast-check tests in non-watch mode, TypeScript checking, and the Vite production build.
- [x] 8.3 Run dependency vulnerability checks using `dotnet list package --vulnerable` and `npm audit`; document the existing SECURITY-10 CI-scanning deviation separately from these manual checks.
- [x] 8.4 Back up current built-in definitions, apply migration 004 to the configured local development database, and verify exactly the approved catalog is returned by the API.
- [x] 8.5 Restart affected local application processes to clear preset caches.
- [x] 8.6 Generate representative test images and complete documented manual visual review of each preset at 0%, 50%, and 100% intensity.
- [x] 8.7 Compare browser preview and server export on representative presets and record any bounded, explained differences.
- [x] 8.8 Smoke-test applying, changing intensity, undoing/redoing, reopening, and exporting a preset without altering manual adjustment sliders.

### Step 9: Final documentation and workflow tracking
- [x] 9.1 Create `aidlc-docs/construction/preset-improvement/preset-validation-report.md` with catalog, automated results, visual-review outcomes, and known limitations.
- [x] 9.2 Update `code-generation-summary.md`, `aidlc-state.md`, and `audit.md` with exact results and modified paths.
- [x] 9.3 Verify every step in this plan is checked immediately upon completion and no application code was written under `aidlc-docs/`.
- [x] 9.4 Present the standardized Code Generation completion message and wait for explicit approval before Build and Test.

## Story Traceability

| Story/Rule | Plan Steps |
|---|---|
| PRESET-1 browse/apply curated built-ins | 1, 2, 3, 4, 6, 8 |
| PRESET-2 non-destructive interaction | 3, 6, 7, 8 |
| PRESET-3 through PRESET-6 custom lifecycle and round-trip safety | 4, 6, 7, 8 |
| EXPORT-1 faithful deterministic export | 5, 6, 7, 8 |
| BR14 catalog content | 1, 2, 3, 4 |
| BR15 intensity blending | 3, 6, 7, 8 |
| SECURITY-10 supply-chain checks | 8.3 |
| PBT-02, PBT-03, PBT-07, PBT-08, PBT-10 | 6, 7, 8 |

## Extension Compliance at Planning

### Security Baseline
- **Compliant**: The plan copies no proprietary assets, adds no untrusted runtime dependency, validates persisted values, scopes migration to built-ins, uses transaction/rollback safeguards, and includes manual vulnerability checks.
- **Existing documented deviation**: SECURITY-10 automated CI vulnerability scanning remains deferred; this plan adds manual checks but does not silently claim the deviation is resolved.
- **N/A for this change**: Authentication, authorization, network policy, credential handling, and upload controls are not changed.
- **Blocking findings**: None at planning time.

### Property-Based Testing
- **Compliant**: The plan includes domain generators, blend/range/determinism invariants, shared parity vectors, shrinking, reproducibility, and complementary example-based coverage in both C# and TypeScript.
- **N/A for this change**: Stateful model-based testing is not required for the pure renderer/catalog functions; the existing edit-history behavior is covered by smoke and regression tests rather than redesigned.
- **Blocking findings**: None at planning time.

## Approval Boundary

No internet research, code modification, package change, or database migration will start until this entire plan is explicitly approved. Approval authorizes applying migration 004 only to the configured local development SQL Server after a backup and rollback script exist; it does not authorize production data changes.
