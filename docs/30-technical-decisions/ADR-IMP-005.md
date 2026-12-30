# ADR-IMP-005 — Separate Gallery sidecar storage from ComfyUI model storage

- **Status:** Accepted
- **Date:** 2026-12-30
- **Related requirements:** REQ-CIV-007; REQ-CIV-009; REQ-CIV-010; REQ-CIV-011; REQ-CIV-012; REQ-SET-004

## Context

A Civitai LoRA archive stores a model file beside the archive's LoRA folder and stores its metadata sidecar inside that LoRA folder. The sidecar contains the `baseModel` value used to choose the ComfyUI model subfolder. The Gallery archive and ComfyUI serve different purposes and must not receive the same pair of files.

## Decision

For a LoRA named `Ch_Anima_V1`:

- Source model: `<ArchiveRoot>/Ch_Anima_V1.safetensors`.
- Source sidecar: `<ArchiveRoot>/Ch_Anima_V1/Ch_Anima_V1.safetensors.json`.
- Gallery sidecar destination: `<GalleryPath>/Civitai Archive/Ch_Anima_V1/Ch_Anima_V1.safetensors.json`.
- ComfyUI model destination: `<ComfyUiLoraPath>/<mapped baseModel folder>/Ch_Anima_V1.safetensors`.

The sidecar keeps its complete original name and is copied only into the Gallery archive folder. It is not copied into ComfyUI. The model is copied only into ComfyUI. Both source files remain untouched.

## Processing and conflict policy

- Process one model pair per LoRA archive folder, not once per image ImportItem.
- Resolve `baseModel` case-insensitively through `AppSettings.LoraSubfolders`. An unknown or missing mapping is an explicit error; never guess.
- Missing model, missing sidecar, invalid JSON, or missing `baseModel` is an explicit model-level failure.
- If an existing destination file has identical SHA-256 content, treat it as already copied. This makes retries idempotent.
- If an existing destination has different content, fail without overwriting it.
- Stage all missing outputs before committing either. If a commit fails, remove any newly committed partner output on a best-effort basis.
- Civitai source files are never moved, renamed, deleted, or rewritten.

## Consequences

The import executor needs the application settings to resolve the ComfyUI root and Base Model mapping. Image-set status remains independent from model-level transfer status; model failures are included in the overall job failure summary. The model pair is not represented as duplicate image ImportItems.

## Validation

See S6.13-T01, S6.13-T02, and S6.13-T03.
