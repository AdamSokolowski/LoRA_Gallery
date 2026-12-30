# Stage 6.12 — Civitai metadata destination naming correction

- **Stage ID:** Stage_6.12
- **Scope:** Correct planner and conflict-resolver destination naming so image_001.jpeg gets image_001.jpeg.json; retain legacy source companion compatibility.
- **Implementation branch:** feature/stage-6.12-civitai-metadata
- **Status:** Implemented, owner-accepted, and integrated into dev by PR #1 (squash merge commit 35f7f9b8690f8ff09a6bf9deebbedd1d5d54279a). Both owner-run acceptance/regression tests passed on the feature-branch code snapshot.

## Requirements and decisions

See [Import Requirements](../../10-requirements/import/IMPORT_REQUIREMENTS.md), [Local Import Requirements](../../10-requirements/import/LOCAL_IMPORT_REQUIREMENTS.md), [Civitai Archive Requirements](../../10-requirements/import/CIVITAI_IMPORT_REQUIREMENTS.md), and the [ADR index](../../30-technical-decisions/DECISIONS_INDEX.md), as applicable.

## Acceptance and regression scenarios

- [S6.12-T01](tests/S6.12-T01.md) — Passed.
- [S6.12-T02](tests/S6.12-T02.md) — Passed.

## Verification

On 2026-12-30, the project owner reported that both S6.12-T01 and S6.12-T02 passed according to their expected results on branch snapshot 7b006c253e37e9304ae6d104bff17a9606b01d3c.

This is owner-reported verification. Detailed test artifacts (directory listings, database extracts, and file hashes) were not supplied and are not claimed here.

## Scope boundary

Safetensors and sidecar transfer to ComfyUI are not part of Stage 6.12. Track that work separately as Stage 6.13 so this change remains focused on Civitai image metadata naming.

## Completion and integration

The Stage 6.12 implementation was merged into dev through [PR #1](https://github.com/AdamSokolowski/LoRA_Gallery/pull/1). The squash merge commit is 35f7f9b8690f8ff09a6bf9deebbedd1d5d54279a. The feature branch is retained. The owner-reported test results refer to the tested feature-branch code snapshot; a separate post-merge build/test run has not been reported.