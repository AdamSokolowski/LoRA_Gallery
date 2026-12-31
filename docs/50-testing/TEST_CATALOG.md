# Test Catalog

The scenario files are kept in the same Stage directory as the implementation work package.

| Test ID | Coverage | Specification | Execution |
|---|---|---|---|
| S6.1-T01 | Atomic persistence of a job and items | Drafted | Not re-run on current HEAD |
| S6.2-T01 | Repository retrieval, status update, timestamps | Drafted | Not re-run on current HEAD |
| S6.3-T01 | Separate Local/Civitai planning | Drafted | Not re-run on current HEAD |
| S6.4-T01 | Local Move | Drafted | Not re-run on current HEAD |
| S6.4-T02 | Local Link | Drafted | Not re-run on current HEAD |
| S6.5-T01 | Skip/Replace/Manual Rename/Add Index | Drafted | Not re-run on current HEAD |
| S6.6-T01 | Replace rollback | Drafted | Not re-run on current HEAD |
| S6.7-T01 | Duplicate-in-batch planning and preview | Drafted | Not re-run on current HEAD |
| S6.8-T01 | Three same-name Local images, Add Index | Drafted | Owner reported Local import success generally; this exact scenario not independently confirmed |
| S6.9-T01 | Nested/multiple Civitai LoRA archive root | Drafted | Earlier Civitai test reported failed; not passed |
| S6.10-T01 | Local without Images/Full and staging isolation | Drafted | Not re-run on current HEAD |
| S6.11-T01 | Thumbnail + required JSON + optional Full | Drafted | Stage 6.11 fix1 test/build not confirmed |
| S6.11-T02 | Preferred and legacy JSON companion discovery | Drafted | Stage 6.11 fix1 test/build not confirmed |
| S6.12-T01 | Civitai destination name image_001.jpeg.json | Approved | Passed — owner-reported 2026-12-30 |
| S6.12-T02 | Manual Rename/Add Index preserve Civitai suffix | Approved | Passed — owner-reported 2026-12-30 |
| S6.13-T01 | Two image ImportItems, mixed Full presence, and one model/sidecar move per LoRA folder | Approved | Previous copy-only version passed; move behavior requires rerun |
| S6.13-T02 | Independent model/sidecar moves, image-metadata fallback, interactive mapping, path safety, idempotency, and independent conflicts | Approved | Previous copy-only version passed; move behavior requires rerun |
| S6.13-T03 | Commit-before-delete guarantees, source retention on conflicts, and retry after an already-committed destination | Approved | Pending owner build/test |

Open test scenario files:
`docs/60-stages/stage-6-import-engine/tests/`

Add a row here whenever a scenario is created. Do not infer pass/fail from implementation status.
