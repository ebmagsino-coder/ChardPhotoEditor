# Portrait Depth (ML Segmentation) — Clarification Question

Your answer to Question 2 (automatic subject/background separation via ML) is a real architecture change, not just a new slider. Here's what it actually involves, and I need one more confirmation before proceeding.

## What This Requires
- **A segmentation model**: e.g., a pre-trained portrait/person segmentation model (such as MediaPipe Selfie Segmentation or a U2-Net variant) exported to ONNX format.
- **An ML inference runtime**: `Microsoft.ML.OnnxRuntime` NuGet package (a new dependency, native binaries, larger deploy footprint — similar in kind to the SkiaSharp native-asset download experience we already went through, possibly larger).
- **Model file storage**: the ONNX model file itself (typically 5-50+ MB) needs to ship with the backend and be loaded at startup.
- **Processing time increase**: segmentation inference adds real CPU (or GPU, if available) time per photo — this affects the NFR Requirements' server-side render performance target (currently "under 10 seconds," which should still hold on modest hardware, but is worth flagging).
- **New business rule**: how the blurred background composites with the crop/rotation/adjustment pipeline (e.g., segmentation should logically run BEFORE crop, on the rotated/flipped image, then the background-blur mask travels through the rest of the pipeline).

This deviates from the "personal-scale, no heavy infra" NFR profile decided earlier — not blocking, just a real scope/complexity increase you should knowingly accept.

## Clarification Question 1: Confirm Technical Approach
A) Yes, proceed with ONNX Runtime + a pre-trained portrait segmentation model (e.g., MediaPipe Selfie Segmentation, MIT-licensed) — I accept the added dependency size and processing time
B) Actually, let's go with the simpler manual blur mask (Option A from the original question) instead — no ML, just a user-positioned blur ellipse. Cheaper, faster, no new dependencies.
C) Skip Portrait Depth entirely for now — implement the other adjustments (grain/clarity/texture/dehaze) and presets, revisit Portrait Depth later
X) Other (please describe after [Answer]: tag below)

[Answer]: X. Go with A if free. B if A is not free.

## Clarification Question 2 (only if you chose A above): Segmentation Granularity
If proceeding with ML segmentation, should the blur intensity be adjustable (like other adjustments, -100..100), or is it just an on/off toggle?

A) Adjustable intensity slider (0-100, controlling blur radius/strength applied to the segmented background) — consistent with other adjustments
B) Simple on/off toggle (background is blurred at one fixed strength when enabled)
X) Other (please describe after [Answer]: tag below)

[Answer]: A
