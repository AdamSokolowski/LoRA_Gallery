# Stage 6.12 — Civitai metadata destination naming correction

- **Stage ID:** `Stage_6.12`
- **Scope:** Correct planner and conflict-resolver destination naming so image_001.jpeg gets image_001.jpeg.json; retain legacy source companion compatibility. Implemented on `feature/stage-6.12-civitai-metadata`; build and owner-run tests pending. See OPEN-IMP-001.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.12-T01](tests/S6.12-T01.md)
- [S6.12-T02](tests/S6.12-T02.md)

## Verification

Historical owner confirmations are summarized here only where known. Scenario-specific results must be recorded in the linked test files. Current HEAD build/test has not been independently verified by this documentation change.

## Scope boundary

Safetensors and sidecar transfer to ComfyUI are not part of Stage 6.12. Track that work separately (planned Stage 6.13) so this change remains focused on Civitai image metadata naming.

## Open points

Do not infer completion from this Stage note. See [Project State](../../00-overview/PROJECT_STATE.md) for the current branch's implementation gaps and next task.
