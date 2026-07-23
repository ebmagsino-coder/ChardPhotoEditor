# Requirements Clarification Questions

Please answer each question by filling in the letter choice after the `[Answer]:` tag. If none of the options match your needs, choose the last option (Other) and describe your preference.

## Question 1: Core Purpose & Users
Who is the primary user of this photo editing web app?

A) Casual/hobbyist photographers wanting simple crop/adjust/preset tools
B) Semi-professional/professional photographers needing precise, Lightroom-like controls (histograms, curves, non-destructive editing)
C) Both casual and professional users with a tiered feature set
X) Other (please describe after [Answer]: tag below)

[Answer]: A

## Question 2: Photo Storage & Upload
How should photos get into the app and where should they be stored?

A) Users upload photos from their device; stored in cloud storage (e.g., S3-compatible) tied to their account
B) Users upload photos from their device; stored only temporarily (session-based, not persisted long-term)
C) Support both device upload and importing from cloud drives (Google Drive/Dropbox) in addition to persistent storage
X) Other (please describe after [Answer]: tag below)

[Answer]: X. upload from device and let us store in local database. I prefer mssql.

## Question 3: Editing Model
Should edits (crop, adjustments, presets) be non-destructive (like Lightroom, keeping the original and reapplying edits as instructions) or destructive (directly modifying the saved image)?

A) Non-destructive — store original + edit instructions, render on demand/export
B) Destructive — apply and save edits directly to the image
C) Other (please describe after [Answer]: tag below)

[Answer]: A

## Question 4: Adjustment Features Scope
Which adjustment tools should be included in the initial version? (Select the option that best matches desired scope)

A) Basic set: crop/rotate, exposure, contrast, saturation, brightness
B) Standard set: Basic + white balance, highlights/shadows, sharpening, vignette
C) Advanced set: Standard + curves, HSL per-channel, split toning, noise reduction, lens corrections
X) Other (please describe after [Answer]: tag below)

[Answer]: B

## Question 5: Presets
How should presets work?

A) A curated set of built-in presets (e.g., "Vivid", "B&W", "Vintage") users can apply with one click
B) Built-in presets plus the ability for users to save their own custom presets
C) Built-in presets, custom presets, AND ability to import/export/share preset files
X) Other (please describe after [Answer]: tag below)

[Answer]: C

## Question 6: Accounts & Authentication
Does the app need user accounts/authentication?

A) Yes — standard email/password (or OAuth) authentication with per-user photo libraries
B) No — anonymous/single-session usage, no accounts needed (e.g., a local tool, edit-and-download)
C) Other (please describe after [Answer]: tag below)

[Answer]: A

## Question 7: Processing Location
Where should the actual image processing (crop, filters, adjustments) happen?

A) Client-side (in-browser, using Canvas/WebGL/WASM) for instant preview, with server-side only for final export/storage
B) Server-side for all processing (browser just sends parameters, server renders images)
C) Hybrid — real-time preview client-side, final high-quality render server-side
X) Other (please describe after [Answer]: tag below)

[Answer]: C

## Question 8: Deployment Target
Where do you plan to deploy/host this application?

A) Cloud provider (AWS/Azure/GCP)
B) Self-hosted on-premises or a personal server/VPS
C) Not decided yet — recommend the best option
X) Other (please describe after [Answer]: tag below)

[Answer]: B

## Question 9: Scale & Performance Expectations
What's the expected scale for this application?

A) Personal/small project — a handful of users, modest image sizes
B) Small-to-medium team/community tool — dozens to hundreds of users
C) Production SaaS product — needs to scale to many concurrent users and large image files (RAW/high-res)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

## Question 10: File Format Support
Which image formats need to be supported for import?

A) Common web formats only (JPEG, PNG, WebP)
B) Common web formats + HEIC
C) Common web formats + RAW camera formats (CR2, NEF, ARW, DNG, etc.)
X) Other (please describe after [Answer]: tag below)

[Answer]: B

## Question: Security Extensions
Should security extension rules be enforced for this project?

A) Yes — enforce all SECURITY rules as blocking constraints (recommended for production-grade applications)
B) No — skip all SECURITY rules (suitable for PoCs, prototypes, and experimental projects)
X) Other (please describe after [Answer]: tag below)

[Answer]: A

## Question: Property-Based Testing Extension
Should property-based testing (PBT) rules be enforced for this project?

A) Yes — enforce all PBT rules as blocking constraints (recommended for projects with business logic, data transformations, serialization, or stateful components)
B) Partial — enforce PBT rules only for pure functions and serialization round-trips (suitable for projects with limited algorithmic complexity)
C) No — skip all PBT rules (suitable for simple CRUD applications, UI-only projects, or thin integration layers with no significant business logic)
X) Other (please describe after [Answer]: tag below)

[Answer]: A
