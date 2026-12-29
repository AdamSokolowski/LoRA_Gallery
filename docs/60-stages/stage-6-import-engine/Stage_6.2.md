# Stage 6.2 — Import persistence operations

- **Stage ID:** `Stage_6.2`
- **Scope:** Completed persistence operations used by planning/execution: job/item retrieval, updates, completion, UTC timestamp serialization. Files: Repositories/ImportRepository.cs, Services/SqliteConnectionFactory.cs. Build reported successful with Stage 6.1–6.2.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.2-T01](tests/S6.2-T01.md)

## Verification

Historical owner confirmations are summarized here only where known. Scenario-specific results must be recorded in the linked test files. Current HEAD build/test has not been independently verified by this documentation change.

## Open points

Do not infer completion from this Stage note. See [Project State](../../00-overview/PROJECT_STATE.md) for the current branch's implementation gaps and next task.
