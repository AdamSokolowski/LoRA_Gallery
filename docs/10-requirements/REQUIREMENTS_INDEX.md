# Requirements Index

Requirements describe approved intended behavior. They are not a mirror of current code. Statuses are labeled Approved, Proposed, or Needs clarification.

## Import
- [REQ-IMP-001] Separate Local and Civitai source contracts — Approved.
- [REQ-IMP-002] Import planning is persisted before execution — Approved.
- [REQ-IMP-003] Resolve conflicts for the complete image set — Approved.
- [REQ-IMP-004] Avoid partial destination sets after failure — Approved.
- [REQ-LOC-001..006] Local import behaviors — see [Local Import Requirements](import/LOCAL_IMPORT_REQUIREMENTS.md).
- [REQ-CIV-001..008] Civitai Archive behaviors — see [Civitai Import Requirements](import/CIVITAI_IMPORT_REQUIREMENTS.md).

## Data and configuration
- [REQ-DB-001..004] SQLite is an index and supports durable import tracking — [Database Requirements](DATABASE_REQUIREMENTS.md).
- [REQ-SET-001..004] Configured Gallery/ComfyUI locations and Base Model folder mapping — [Settings Requirements](SETTINGS_REQUIREMENTS.md).

## Traceability rule

Each new requirement must include:
- a concise normative statement;
- rationale and boundary/exception cases;
- acceptance scenario IDs;
- relevant ADRs;
- expected code/module ownership;
- current implementation status, when known.

Use test scenarios to clarify edge cases before implementation, but do not allow a test to silently amend an approved requirement.
