# Import Requirements

## Approved requirements

### REQ-IMP-001 — Source workflows are distinct
Local and Civitai Archive are separate import source types with different discovery, validation, file-generation, and source-mutation rules.

Tests: S6.3-T01, S6.9-T01, S6.11-T01.

### REQ-IMP-002 — Persist an import plan
Before executing a batch, persist one ImportJobs record and its ImportItems. The plan must make source paths, planned destinations, status, and detected issues inspectable.

Tests: S6.1-T01, S6.2-T01, S6.3-T01.

### REQ-IMP-003 — Conflict decision applies to a whole image set
A conflict decision applies to the related Full, Metadata, and Thumbnail outputs as one logical item. It must not leave the components with inconsistent names.

Supported decisions: Skip, Replace, Manual Rename, Add Index.

Tests: S6.5-T01, S6.8-T01.

### REQ-IMP-004 — Safe execution
Prepare output in staging, commit the set only after preparation succeeds, and roll back committed files and restore backups on failure. Preserve recovery data if rollback itself cannot restore a file.

Tests: S6.4-T01, S6.6-T01.

### REQ-IMP-005 — Report outcomes
Expose imported, failed, and skipped counts and enough per-file error information to identify the failed item. Persist final job/item statuses.

Tests: S6.10-T01, S6.12-T03.

### REQ-IMP-006 — Correct source classification
Every job must retain the actual source type selected by the user. Civitai Archive input must never be persisted as Local.

Tests: S6.9-T01, S6.11-T01.

## Scope boundary

The current executor does not insert completed imports into the Images SQLite table. That integration is a separate open requirement for the next import/gallery integration work; see OPEN-IMP-004 in Project State.
