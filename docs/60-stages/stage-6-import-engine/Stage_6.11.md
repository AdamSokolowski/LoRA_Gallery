# Stage 6.11 — Separate Local and Civitai image-set workflows

- **Stage ID:** `Stage_6.11`
- **Scope:** Separated Local and Civitai planning/preparation. Civitai uses Thumbnails as primary source, requires JSON metadata, and treats Full as optional. Local retains normal image selection, generated JSON/thumbnail, and Move/Link. Stage 6.11 fix1 prepared but no owner build/test confirmation recorded.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.11-T01](tests/S6.11-T01.md)
- [S6.11-T02](tests/S6.11-T02.md)

## Verification

Historical owner confirmations are summarized here only where known. Scenario-specific results must be recorded in the linked test files. Current HEAD build/test has not been independently verified by this documentation change.

## Open points

Do not infer completion from this Stage note. See [Project State](../../00-overview/PROJECT_STATE.md) for the current branch's implementation gaps and next task.
