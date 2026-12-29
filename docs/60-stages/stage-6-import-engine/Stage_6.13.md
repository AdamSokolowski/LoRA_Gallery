# Stage 6.13 — Civitai safetensors transfer to ComfyUI

- **Stage ID:** `Stage_6.13`
- **Scope:** Add archive-level copy of each LoRA .safetensors file and its .safetensors.json sidecar to ComfyUiLoraPath, mapping sidecar Base Model through AppSettings.LoraSubfolders. Copy only; preserve archive source. Approved intent; detailed conflict policy and implementation pending. See OPEN-IMP-002.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.13-T01](tests/S6.13-T01.md)
- [S6.13-T02](tests/S6.13-T02.md)
- [S6.13-T03](tests/S6.13-T03.md)

## Verification

Historical owner confirmations are summarized here only where known. Scenario-specific results must be recorded in the linked test files. Current HEAD build/test has not been independently verified by this documentation change.

## Open points

Do not infer completion from this Stage note. See [Project State](../../00-overview/PROJECT_STATE.md) for the current branch's implementation gaps and next task.
