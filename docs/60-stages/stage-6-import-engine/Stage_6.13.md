# Stage 6.13 — Civitai safetensors transfer and sidecar preservation

- **Stage ID:** `Stage_6.13`
- **Branch:** `feature/stage-6.13-safetensors-transfer`
- **Base:** `dev` at `6d8e0acc77c204a88e9dcd043354e1b71395bca0`
- **Status:** Implemented; owner build and acceptance tests pending.
- **Scope:** Copy each archive LoRA `.safetensors` model once to `ComfyUiLoraPath/<mapped Base Model folder>/`. Copy its `.safetensors.json` sidecar to the corresponding Gallery archive LoRA folder, preserving the complete filename. The sidecar is **not** copied to ComfyUI. Source archive files remain untouched.

## Approved path contract

Given:

- Model source: `X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1.safetensors`
- Sidecar source: `X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Ch_Anima_V1.safetensors.json`
- Sidecar property: `"baseModel": "Anima"`
- Gallery root: `Y:\Gallery_DB_Target_Folder`
- ComfyUI LoRA root (`ComfyUiLoraPath`): `Y:\ComfyUI\models\loras\imported`
- Mapping: `Anima -> anima`

Expected destinations:

- Sidecar: `Y:\Gallery_DB_Target_Folder\Civitai Archive\Ch_Anima_V1\Ch_Anima_V1.safetensors.json`
- Model: `Y:\ComfyUI\models\loras\imported\anima\Ch_Anima_V1.safetensors`

The sidecar remains in the Gallery archive. It is not placed next to the model in ComfyUI.

## Execution behavior

- Image ImportItems continue to represent Thumbnail + required image JSON + optional Full.
- After image items are processed, the executor discovers unique LoRA folders from the Civitai image source paths and processes each model once.
- The model filename is based on the LoRA folder name and preserved at the destination.
- The sidecar `baseModel` value is matched case-insensitively against `AppSettings.LoraSubfolders`.
- Empty mapping value targets the ComfyUI root. Non-empty mapping must remain inside `ComfyUiLoraPath`.
- Both files are staged before commit. If either commit fails, newly committed partner output is removed on a best-effort basis.
- Identical existing destination files are accepted as already copied. Different existing content is a model-level error; no overwrite occurs.
- Missing model/sidecar, invalid JSON, missing/unknown Base Model, or unsafe mapping is reported as a model-level failure. Image items retain their own execution results.
- Source model and sidecar are never modified.

## Requirements, decisions, and tests

- Requirements: REQ-CIV-007, REQ-CIV-009 through REQ-CIV-012, REQ-SET-004.
- Decision: [ADR-IMP-005](../../30-technical-decisions/ADR-IMP-005.md).
- Acceptance/regression scenarios: S6.13-T01 (two image ImportItems in one LoRA folder, one image with Full and one without, and exactly one model/sidecar transfer); S6.13-T02 (independent missing-asset, metadata, mapping, idempotency, and destination-conflict cases).

Test scenarios use the shared fixture authoring defaults documented in the [Testing Guide](../../50-testing/TESTING_GUIDE.md#fixture-authoring-conventions-for-windows-civitai-archive-tests). The concrete scenario files list complete source/destination paths and only independent settings or file contents; they do not repeat folder names and filename components already visible in those paths.

## Verification

Code has been committed to the feature branch. No build or runtime test has been performed by the assistant. Owner-run build and S6.13 scenarios are pending.
