# Stage 6.13 — Civitai model transfer and independent sidecar preservation

- **Stage ID:** Stage_6.13
- **Branch:** feature/stage-6.13-safetensors-transfer
- **Base:** dev at 6d8e0acc77c204a88e9dcd043354e1b71395bca0
- **Status:** Updated implementation in progress; owner build and acceptance tests pending.
- **Scope:** Copy the .safetensors model to the mapped ComfyUI folder when available. Independently copy an existing .safetensors.json sidecar to the matching Gallery archive folder. Never copy sidecar into ComfyUI. Civitai source assets remain unchanged throughout development and testing.

## Approved path contract

Given:
- Model source: X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1.safetensors
- Sidecar source: X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Ch_Anima_V1.safetensors.json
- GalleryPath: Y:\Gallery_DB_Target_Folder
- ComfyUiLoraPath: Y:\ComfyUI\models\loras\imported
- LoraSubfolders: Anima -> anima

Expected destinations:
- Sidecar: Y:\Gallery_DB_Target_Folder\Civitai Archive\Ch_Anima_V1\Ch_Anima_V1.safetensors.json
- Model: Y:\ComfyUI\models\loras\imported\anima\Ch_Anima_V1.safetensors

## Model Base Model resolution

- First use a non-empty top-level baseModel in a valid sidecar.
- If the sidecar is missing, invalid, or lacks baseModel, scan image Metadata companions for that LoRA in deterministic ordinal path order and use the first valid model.baseModel.
- If no usable metadata value exists, warn and skip model copy. An existing sidecar is still copied.
- If no LoraSubfolders key exists for the resolved Base Model, display the mapping dialog. It offers an existing configured folder, the ComfyUI root, a new relative folder, or Skip model import. Persist the selected mapping in settings.json.
- Reject rooted paths and '.' or '..' path segments; ensure the resolved destination remains within ComfyUiLoraPath.

## Independent asset behavior

- Missing model: warn; preserve an existing sidecar in Gallery.
- Missing sidecar: warn; use image Metadata fallback if available and copy the model.
- Invalid sidecar JSON: warn; preserve the sidecar bytes and use image Metadata fallback.
- Valid sidecar without baseModel: warn; preserve sidecar and use image Metadata fallback.
- Unknown Base Model: ask the user to choose a mapping or skip model import.
- Sidecar and model destination conflicts are checked independently. Identical content is accepted; different content is never overwritten.
- Process each LoRA once regardless of image ImportItem count.
- Copy all Civitai assets during development/testing. Do not move or delete source files.

## Requirements, decisions, and tests

- Requirements: REQ-CIV-007, REQ-CIV-009 through REQ-CIV-015, REQ-SET-004.
- Decision: ADR-IMP-005.
- S6.13-T01 verifies two images from one LoRA, mixed Full presence, and one model/sidecar transfer.
- S6.13-T02 verifies missing model/sidecar, metadata fallback, invalid/incomplete sidecar preservation, interactive unknown mapping, path safety, idempotency, and independent destination conflicts.

## Verification

Implementation is in progress on the feature branch. No build or runtime test has been performed by the assistant. Owner-run build and acceptance tests remain pending.
