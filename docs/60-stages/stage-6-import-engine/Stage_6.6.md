# Stage 6.6 — Replace with backup and rollback

- **Stage ID:** `Stage_6.6`
- **Scope:** Extended execution so Replace backs up destination members, commits the new set, and restores backups on failure. File: Services/ImportExecutionService.cs. Owner reported successful compilation; rollback scenario still needs current-HEAD regression run.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.6-T01](tests/S6.6-T01.md)

## Verification

Historical owner confirmations are summarized here only where known. Scenario-specific results must be recorded in the linked test files. Current HEAD build/test has not been independently verified by this documentation change.

## Open points

Do not infer completion from this Stage note. See [Project State](../../00-overview/PROJECT_STATE.md) for the current branch's implementation gaps and next task.
