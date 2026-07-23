# Requirements Document: ChardPhotoEditor

## Intent Analysis Summary

- **User Request**: Build a web application that works like Adobe Lightroom for cropping photos, adjusting photos, and applying presets. Suggest the best language for backend and frontend.
- **Request Type**: New Project (Greenfield)
- **Scope Estimate**: System-wide (new full-stack application: frontend, backend API, database, image processing)
- **Complexity Estimate**: Moderate (non-destructive editing model, hybrid client/server image processing, custom preset import/export, MSSQL-backed storage of binary image data)

## Project Context (from clarification answers)

- **Primary Users**: Casual/hobbyist photographers wanting simple crop/adjust/preset tools.
- **Storage**: Photos uploaded from the user's device and persisted in a local **MSSQL** database (user's explicit preference), rather than cloud object storage.
- **Editing Model**: Non-destructive — original image is preserved; edits are stored as a set of instructions/parameters and re-applied on preview/export.
- **Feature Scope**: Standard adjustment set — crop/rotate, exposure, contrast, saturation, brightness, white balance, highlights/shadows, sharpening, vignette.
- **Presets**: Built-in curated presets, user-created custom presets, and import/export/sharing of preset files.
- **Accounts**: Standard authentication (email/password or OAuth) with per-user photo libraries.
- **Processing Location**: Hybrid — real-time adjustment preview rendered client-side; final high-quality render/export happens server-side.
- **Deployment**: Self-hosted (on-premises server or personal VPS), not a public cloud-managed deployment.
- **Scale**: Personal/small project — a handful of users, modest image sizes.
- **File Formats**: Common web formats (JPEG, PNG, WebP) plus HEIC.
- **Security Extension**: Enabled — security baseline rules are enforced as blocking constraints for the rest of this workflow.
- **Property-Based Testing Extension**: Enabled — PBT rules are enforced as blocking constraints, particularly relevant here for image-adjustment math (pure transforms) and preset serialization round-trips.

**Note on scope consistency**: The user selected "casual/hobbyist" as the primary audience (simple tools) while also requesting a fairly complete adjustment set and preset import/export. This is not contradictory — it reflects a **simple-to-use app with a moderately rich feature set**, prioritizing ease of use over professional-grade tools like curves, HSL panels, or RAW support (explicitly excluded by the Q4/Q10 answers).

## Functional Requirements

### FR1. Authentication & User Accounts
- FR1.1 Users can register with email/password.
- FR1.2 Users can log in and log out.
- FR1.3 Each user has a private photo library; users cannot access other users' photos.

### FR2. Photo Upload & Library
- FR2.1 Users can upload photos from their device in JPEG, PNG, WebP, or HEIC format.
- FR2.2 Uploaded photos (original binary + metadata) are persisted in an MSSQL database.
- FR2.3 Users can view a library/grid of their uploaded photos with thumbnails.
- FR2.4 Users can delete photos from their library.
- FR2.5 HEIC images are transcoded to a web-displayable format (e.g., JPEG) for preview/thumbnail purposes while the original is retained.

### FR3. Non-Destructive Editing Model
- FR3.1 The original uploaded image is never overwritten by edits.
- FR3.2 Edits (crop, adjustments, applied preset) are stored as a structured, serializable set of edit instructions associated with the photo.
- FR3.3 Users can revert any edit back to the original at any time.
- FR3.4 Users can re-open a previously edited photo and continue editing from the last saved edit state.

### FR4. Crop & Transform
- FR4.1 Users can crop a photo using a draggable/resizable crop box.
- FR4.2 Users can rotate a photo (90° increments and free rotation).
- FR4.3 Users can flip a photo horizontally/vertically.
- FR4.4 Common aspect ratio presets are available for cropping (e.g., 1:1, 4:3, 16:9, original).

### FR5. Adjustments (Standard Set)
- FR5.1 Exposure adjustment (slider).
- FR5.2 Contrast adjustment (slider).
- FR5.3 Saturation adjustment (slider).
- FR5.4 Brightness adjustment (slider).
- FR5.5 White balance adjustment (temperature/tint sliders).
- FR5.6 Highlights and shadows adjustment (sliders).
- FR5.7 Sharpening adjustment (slider).
- FR5.8 Vignette effect (slider/intensity control).
- FR5.9 All adjustments preview in real time as the user manipulates the controls.
- FR5.10 Users can reset any individual adjustment or all adjustments to default.

### FR6. Presets
- FR6.1 The app ships with a curated set of built-in presets (e.g., "Vivid", "B&W", "Vintage") applying a pre-defined combination of adjustments.
- FR6.2 Users can apply a preset with one click/tap, and further fine-tune adjustments afterward.
- FR6.3 Users can save their current adjustment state as a new custom preset with a name.
- FR6.4 Users can manage (rename, delete) their custom presets.
- FR6.5 Users can export a preset (built-in or custom) to a shareable file.
- FR6.6 Users can import a preset file shared by another user or exported previously.

### FR7. Preview & Export
- FR7.1 Adjustment and crop previews render client-side in near real time (target sub-200ms perceived latency per slider change).
- FR7.2 Final export (download) triggers a server-side high-quality render that applies the full edit instruction set to the original image.
- FR7.3 Users can choose export format (JPEG/PNG/WebP) and quality/resolution options.
- FR7.4 Users can download the exported, edited photo.

## Non-Functional Requirements

### NFR1. Security (Security Baseline extension — ENABLED)
- NFR1.1 All authentication credentials are hashed using a strong, adaptive algorithm (e.g., bcrypt/Argon2); plaintext passwords are never stored or logged.
- NFR1.2 All API endpoints enforce authorization checks so users can only access/modify their own photos, edits, and presets.
- NFR1.3 File uploads are validated (content-type/magic-byte checking, size limits) to prevent malicious file uploads.
- NFR1.4 All input from clients (edit parameters, preset data, filenames) is validated and sanitized server-side before persistence or processing.
- NFR1.5 Database access uses parameterized queries/ORM exclusively; no dynamic SQL string concatenation.
- NFR1.6 Secrets (DB connection strings, auth signing keys) are stored in configuration/environment variables, never committed to source control.
- NFR1.7 Transport is secured via HTTPS/TLS in any non-local deployment.

### NFR2. Performance
- NFR2.1 Client-side adjustment preview updates render within ~200ms of a slider change for images up to typical consumer camera/phone resolution.
- NFR2.2 Server-side export rendering completes within a few seconds for a single image under personal-scale usage.

### NFR3. Data Integrity & Non-Destructiveness
- NFR3.1 Original image binary data is immutable once uploaded; only edit-instruction records and derived renders/exports change.
- NFR3.2 Edit instruction data is versioned or timestamped so history/revert is reliable.

### NFR4. Usability
- NFR4.1 The editing UI favors simplicity and discoverability appropriate for casual/hobbyist users (clear labeled sliders, sensible defaults, one-click presets) over dense professional tooling.
- NFR4.2 The application is usable on desktop browsers at minimum; responsive layout is a plus but not a hard requirement given personal scale.

### NFR5. Testability (Property-Based Testing extension — ENABLED)
- NFR5.1 Pure adjustment/transform functions (e.g., applying exposure/contrast/saturation math, crop geometry calculations) are implemented as pure functions suitable for property-based testing (e.g., idempotence of reset, round-trip serialization of edit instructions, boundary behavior at slider min/max).
- NFR5.2 Preset serialization/deserialization (export/import) round-trips are covered by property-based tests to guarantee no data loss.

### NFR6. Deployment & Operations
- NFR6.1 The application is deployable to a self-hosted server/VPS (no dependency on managed cloud-only services).
- NFR6.2 MSSQL is the system of record for photos, users, edits, and presets; a locally installable/self-hosted SQL Server (or SQL Server Express/Developer edition) is assumed for personal-scale deployment.

## Out of Scope (for this iteration, based on clarification answers)
- RAW camera format support (CR2, NEF, ARW, DNG, etc.).
- Professional-grade tools: curves, per-channel HSL, split toning, noise reduction, lens correction profiles.
- Cloud object storage (S3-equivalent) or cloud-drive import (Google Drive/Dropbox).
- Multi-tenant SaaS scaling (high concurrency, large user bases) — explicitly personal/small scale.

## Suggested Technology Direction (preliminary)

The user asked for a language recommendation for both backend and frontend. Based on the requirements above — particularly the MSSQL preference, self-hosted Windows-friendly deployment, and hybrid client/server image processing — the following direction is recommended. This will be formally confirmed during the Construction Phase's **NFR Requirements** stage, where tech stack selection is finalized per unit.

- **Backend**: **C# / ASP.NET Core Web API** (.NET 8)
  - First-class, native MSSQL integration via Entity Framework Core / Microsoft.Data.SqlClient — directly matches the user's MSSQL preference.
  - Strong built-in support for authentication (ASP.NET Core Identity), file handling, and validation.
  - Mature server-side image processing libraries (ImageSharp or SkiaSharp) for high-quality export rendering, HEIC transcoding, and thumbnail generation.
  - Runs well on self-hosted Windows or Linux VPS environments (Kestrel), fitting the "personal/self-hosted" deployment answer.

- **Frontend**: **TypeScript + React**
  - Canvas-based editing surface using the HTML5 Canvas API / WebGL (e.g., via a library like Fabric.js or Konva.js for crop/transform interactions) combined with CSS/WebGL filter shaders for real-time adjustment previews — matches the "client-side preview, server-side final render" hybrid requirement.
  - TypeScript gives type safety for the structured edit-instruction model shared conceptually with the C# backend DTOs.
  - React's component model suits a panel-based editor UI (sliders, histograms, preset gallery) similar to Lightroom's layout.

- **Database**: **Microsoft SQL Server** (Express/Developer edition for personal-scale self-hosting), storing image binaries (`VARBINARY(MAX)` or FILESTREAM) and edit-instruction/preset data as structured relational rows (or JSON columns for flexible edit-instruction payloads).

*(Alternative stacks such as Node.js/TypeScript on the backend were considered but ASP.NET Core is recommended given the explicit MSSQL preference and tighter, more mature tooling around SQL Server integration and image processing on that platform.)*

## Summary

This is a personal-scale, self-hosted, non-destructive photo editor for casual users: upload photos (JPEG/PNG/WebP/HEIC), crop/rotate/adjust with a standard set of tools, apply/save/share presets, preview edits instantly in the browser, and export high-quality final images rendered server-side. Data is stored in MSSQL. Security baseline and property-based testing rules are both enabled for the remainder of this workflow. Recommended stack: **ASP.NET Core (C#) backend + React/TypeScript frontend + MSSQL**.
