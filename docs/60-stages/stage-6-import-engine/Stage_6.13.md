# Stage 6.13 — Civitai archive asset move and independent sidecar handling

- **Stage ID:** Stage_6.13
- **Branch:** feature/stage-6.13-safetensors-transfer
- **Base:** dev at 6d8e0acc77c204a88e9dcd043354e1b71395bca0
- **Status:** Move implementation updated; owner build and move acceptance tests pending.
- **Scope:** Move Thumbnail, Metadata, optional Full, the .safetensors model, and existing .safetensors.json sidecar to their approved destinations. The model goes to the mapped ComfyUI folder; the sidecar remains in the matching Gallery archive folder. Never place the sidecar in ComfyUI.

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
- If no usable metadata value exists, warn and skip model transfer. An existing sidecar is still moved independently.
- If no LoraSubfolders key exists for the resolved Base Model, display the mapping dialog. It offers an existing configured folder, the ComfyUI root, a new relative folder, or Skip model import. Persist the selected mapping in settings.json.
- Reject rooted paths and '.' or '..' path segments; ensure the resolved destination remains within ComfyUiLoraPath.

## Independent asset behavior

- Missing model: warn; move an existing sidecar to Gallery.
- Missing sidecar: warn; use image Metadata fallback if available and move the model.
- Invalid sidecar JSON: warn; move the sidecar bytes and use image Metadata fallback.
- Valid sidecar without baseModel: warn; preserve sidecar and use image Metadata fallback.
- Unknown Base Model: ask the user to choose a mapping or skip model import.
- Sidecar and model destination conflicts are checked independently. Identical content is accepted and the matching source is removed; different content is never overwritten and its source is retained.
- Process each LoRA once regardless of image ImportItem count.
- Commit each destination before deleting its source. For image sets, commit Thumbnail, Metadata, and optional Full before deleting any source member. A conflict or failed destination commit retains the affected source. A source-deletion failure after commit leaves the destination intact and is reported as a warning.

## Requirements, decisions, and tests

- Requirements: REQ-CIV-007, REQ-CIV-009 through REQ-CIV-016, REQ-SET-004.
- Decision: ADR-IMP-005.
- S6.13-T01 verifies two images from one LoRA, mixed Full presence, and one model/sidecar move and source removal.
- S6.13-T02 verifies missing model/sidecar, metadata fallback, invalid/incomplete sidecar handling, interactive unknown mapping, path safety, idempotency, and independent destination conflicts.
- S6.13-T03 verifies commit-before-delete, source retention on conflicts/failed commits, and idempotent retry behavior.

## Verification

The owner reported that S6.13-T01 and S6.13-T02 passed on 2026-12-31 under the previous copy-only implementation. Their specifications now reflect move behavior and must be rerun. S6.13-T03 is new. No build or runtime test has been performed by the assistant; owner build and move acceptance tests remain pending.
