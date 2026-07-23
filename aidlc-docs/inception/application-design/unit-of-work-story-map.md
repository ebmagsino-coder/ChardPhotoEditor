# Unit of Work — Story Map

Maps each of the 22 approved user stories to the unit(s) responsible for implementing it. Most stories require work in BOTH units (backend logic/API + frontend UI), reflecting the full-stack nature of nearly every user-facing feature.

| Story ID | Story | Backend API | Frontend Web App |
|---|---|---|---|
| AUTH-1 | Register an account | ✅ Identity component, registration endpoint | ✅ Registration form |
| AUTH-2 | Log in and log out | ✅ Identity component, login/logout endpoints, session mgmt | ✅ Login form, session handling |
| AUTH-3 | Library isolation between users | ✅ Authorization checks on all endpoints | — (no direct UI; enforced server-side) |
| LIB-1 | Upload a photo | ✅ Upload endpoint, validation, storage, thumbnail generation | ✅ Upload UI, file picker |
| LIB-2 | View photo library | ✅ List/get endpoints | ✅ Library grid UI |
| LIB-3 | Delete a photo | ✅ Delete endpoint + cascade delete of edit history/renders | ✅ Delete UI + confirmation dialog |
| CROP-1 | Crop a photo | ✅ Crop persistence in EditEngine | ✅ Draggable/resizable crop box UI + local preview |
| CROP-2 | Select an aspect ratio for cropping | ✅ Crop region validation | ✅ Aspect ratio selector UI |
| CROP-3 | Rotate and flip a photo | ✅ Rotation/flip persistence in EditEngine | ✅ Rotate/flip controls + local preview |
| ADJ-1 | Adjust exposure/contrast/saturation/brightness | ✅ SetAdjustment/ResetAdjustment endpoints | ✅ Sliders + live Canvas preview |
| ADJ-2 | Adjust white balance | ✅ SetAdjustment (temperature/tint) | ✅ Temperature/tint sliders + preview |
| ADJ-3 | Adjust highlights and shadows | ✅ SetAdjustment (highlights/shadows) | ✅ Highlights/shadows sliders + preview |
| ADJ-4 | Apply sharpening and vignette | ✅ SetAdjustment (sharpening/vignette) | ✅ Sharpening/vignette sliders + preview |
| ADJ-5 | Undo, redo, and revert | ✅ Persistent undo/redo/revert history in EditEngine | ✅ Undo/redo/revert UI controls |
| ADJ-6 | Reopen a previously edited photo | ✅ GetCurrentEditState endpoint | ✅ Editor loads last saved state on open |
| PRESET-1 | Browse and apply a built-in preset | ✅ ListPresets, ApplyPreset endpoints, built-in preset seed data | ✅ Preset gallery UI + thumbnails |
| PRESET-2 | Apply a preset over existing manual adjustments | ✅ Partial-overwrite merge logic in ApplyPreset | ✅ Preview update after apply |
| PRESET-3 | Save a custom preset | ✅ SavePreset endpoint + validation | ✅ "Save as preset" UI + naming dialog |
| PRESET-4 | Manage custom presets | ✅ RenamePreset, DeletePreset endpoints (built-in protection) | ✅ Preset management UI |
| PRESET-5 | Import a preset file | ✅ ImportPreset endpoint, validation, auto-suffix logic | ✅ Import file picker + error display |
| PRESET-6 | Export a preset file | ✅ ExportPreset endpoint, serialization | ✅ Export/download trigger UI |
| EXPORT-1 | Export/download an edited photo | ✅ RenderFinal endpoint, format/quality handling | ✅ Export dialog (format/quality selection) + download trigger |

## Coverage Validation

- **Total stories**: 22
- **Stories assigned to Backend API**: 22/22
- **Stories assigned to Frontend Web App**: 21/22 (AUTH-3 is backend-enforced only, with no dedicated frontend UI — it's a cross-cutting authorization guarantee validated by the absence of unauthorized access, not a UI feature)
- **Unassigned stories**: None — full coverage confirmed.
