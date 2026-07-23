# Segmentation Model Directory

This directory should contain `selfie_segmentation.onnx` — a pre-trained portrait/person
segmentation model, required to enable the **PortraitBlur** adjustment (BR13).

## Recommended Model

**MediaPipe Selfie Segmentation** (Apache 2.0 licensed, free for any use, including commercial):
- General model: https://storage.googleapis.com/mediapipe-models/image_segmenter/selfie_segmenter/float16/latest/selfie_segmenter.tflite
- Needs conversion from TFLite to ONNX format (e.g., via `tf2onnx` or `onnx-tf`), or search for
  a community-provided ONNX conversion of this model.

## Behavior Without the Model File

The application **remains fully functional** without this file present:
- `OnnxSegmentationModel.IsAvailable` returns `false`.
- Setting `PortraitBlur` to any value has no visible effect on renders (BR13.3 fail-safe:
  segmentation unavailable -> no blur applied, no error surfaced to the user).
- A warning is logged once at startup noting the model is missing.

## Setup

1. Obtain/convert the model to ONNX format.
2. Place it at `ChardPhotoEditor.Infrastructure/Models/selfie_segmentation.onnx`.
3. Ensure the `.csproj` copies this file to the build/publish output (already configured
   via the `Content` item with `CopyToOutputDirectory` in `ChardPhotoEditor.Infrastructure.csproj`).
4. Restart the application — startup logs will confirm the model loaded successfully.

**This file is intentionally NOT included in source control** (binary model files are
typically excluded from git via `.gitignore` due to size; add an exception here if you want
to version it, or use Git LFS).
