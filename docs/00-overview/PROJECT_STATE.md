# Project State

> Documentation update: 2026-12-30.
> Repository: AdamSokolowski/LoRA_Gallery.
> Stage 6.12 was integrated into dev by PR #1 (squash merge) at 35f7f9b8690f8ff09a6bf9deebbedd1d5d54279a. The owner-reported test snapshot was 7b006c253e37e9304ae6d104bff17a9606b01d3c.

## Branch selection

| Field | Value |
|---|---|
| Production branch | main |
| Development integration branch | dev |
| Active task branch | `feature/stage-6.13-safetensors-transfer` |
| Active task branch purpose | Stage 6.13 — copy model to ComfyUI and preserve sidecar in Gallery archive |
| Completed task branch | feature/stage-6.12-civitai-metadata (based on dev at ae6ef98e288c505c4ae46fa2ea8da6ce25d88f29) |
| Integration status | Stage 6.12 merged into dev by PR #1; Stage 6.13 implementation is on its feature branch and is not yet merged |
| Active implementation Stage | Stage 6.13 — Civitai model transfer and archive sidecar preservation |
| Base branch / starting SHA | `dev` / `6d8e0acc77c204a88e9dcd043354e1b71395bca0` |

**Important:** main is production-only. All feature/fix/docs branches merge into dev. Only dev may merge into main. Stage 6.12 was integrated from its feature branch through PR #1. The feature branch is retained; no branch deletion was requested.

Branch selection procedure: [Branch Policy](BRANCH_POLICY.md).

## Current development area

**Stage 6 — Import Engine.** The import workflow exists in the inspected source. The gallery UI and integration from completed file imports into the Images SQLite index are not present in the inspected snapshot.

## Verification from owner reports

| Area | Status | Evidence |
|---|---|---|
| .NET 10 project and Stage 1–5 foundation | Build previously reported successful | Historical conversation; exact build commit not recorded |
| Stage 6.1–6.6 | Build previously reported successful | Owner confirmations; exact per-stage commit mapping not reconstructed |
| Stage 6.8 | Build previously reported successful and changes pushed | Owner confirmation |
| Local import | Tested successfully in a later round | Owner confirmation; detailed scenario/result should be copied into test record |
| Stage 6.12 / S6.12-T01 | Passed | Owner reported the test passed according to its expected behavior on task branch snapshot 7b006c253e37e9304ae6d104bff17a9606b01d3c on 2026-12-30 |
| Stage 6.12 / S6.12-T02 | Passed | Owner reported the test passed according to its expected behavior on task branch snapshot 7b006c253e37e9304ae6d104bff17a9606b01d3c on 2026-12-30 |
| Stage 6.12 integrated snapshot on dev | Integrated; no post-merge owner build reported | Code was merged by PR #1. S6.12-T01 and S6.12-T02 passed on the feature-branch code snapshot; detailed database/hash evidence was not supplied |
| Stage 6.13 implementation | Implemented on feature branch; build/test pending | Executor implementation commit `a8747400ade88d3d90c1b971fd4065d7f66ebe3c` copies the `.safetensors` model to the mapped ComfyUI folder and the complete `.safetensors.json` sidecar to the matching Gallery archive folder. Static source review completed; owner build and tests pending. |

A prior successful build does not verify a later, different source snapshot. Keep owner-reported results tied to the branch/commit that was tested.

## Current source facts

- Target framework is net10.0-windows; WPF is enabled.
- Settings are loaded from settings.json beside the executable.
- gallery.db is located at Gallery_Path root.
- ImportWindow selects Local or Civitai.
- Local supports Files/Directory and Move/Link.
- Civitai planning scans Images/Thumbnails, requires a metadata companion, and treats Full as optional.
- Civitai execution copies Thumbnail and JSON, copies Full if found, and does not modify the source archive.
- Stage 6.12 planner preserves the complete image filename in the Civitai metadata destination (for example, image_001.jpeg.json).
- Stage 6.12 conflict Manual Rename and Add Index preserve the image extension in the Civitai metadata filename; Local naming remains unchanged.
- Stage 6.13 executor copies each `.safetensors` model once to the mapped ComfyUI directory and copies its `.safetensors.json` sidecar to the corresponding Gallery archive LoRA folder; the sidecar is not copied to ComfyUI. The consolidated S6.13-T01 uses two image fixtures in one LoRA folder: the first has Full and the second intentionally does not. It verifies two image ImportItems but only one model/sidecar transfer. S6.13-T02 contains the independent negative, idempotency, and destination-conflict cases. Test documentation lists complete paths and relevant file contents, with only non-derivable settings as separate values.
- Stage 6.13 model transfer treats identical destination content as already copied and reports differing destination content without overwriting.
- Images.FullRelativePath is NOT NULL in schema v1, although approved Civitai behavior allows missing Full.
- MainWindow remains placeholder content rather than a gallery.

## Open issues

| ID | Issue | Evidence / next action |
|---|---|---|
| OPEN-IMP-001 | Civitai metadata destination name previously dropped the image extension | Resolved and integrated into dev by PR #1 at 35f7f9b8690f8ff09a6bf9deebbedd1d5d54279a. Owner-reported tests S6.12-T01 and S6.12-T02 passed on the feature-branch code snapshot. |
| OPEN-IMP-002 | Stage 6.13 model/sidecar transfer requires owner verification and integration | Implemented on `feature/stage-6.13-safetensors-transfer`; build and S6.13-T01..T02 pending. Model goes to ComfyUI; sidecar stays in Gallery archive. |
| OPEN-IMP-003 | Full-to-Thumbnail gallery fallback is absent | MainWindow is a placeholder. Implement in the gallery stage. |
| OPEN-IMP-004 | Completed imports are not registered in Images | Current executor updates ImportJobs/ImportItems only. Define DB registration/reconciliation. |
| OPEN-IMP-005 | Schema representation of missing Full is unresolved | FullRelativePath is NOT NULL. Decide whether to store the Thumbnail fallback there, alter schema, or add explicit availability. |
| OPEN-IMP-006 | Test evidence is not mapped precisely to current HEAD | Stage 6.12 test outcomes are recorded against the tested snapshot; continue recording exact SHAs and evidence for later stages. |

## Next work

1. For the next implementation task, create a new feature branch from the then-current dev HEAD; do not reuse the completed Stage 6.12 branch for unrelated work.
2. Stage 6.13 implementation and consolidated documentation are on `feature/stage-6.13-safetensors-transfer`; owner build and S6.13-T01..T02 are pending.
3. Resolve the schema/gallery contract for Full-absent items.
4. Integrate successful imports with the Images index.

## Update rule

After each meaningful milestone, record active branch, base branch, current HEAD, changed files, owner-reported build outcome, test IDs and actual outcomes, unresolved issues, and the next action. Do not mark code as verified merely because it was generated or committed. After an accepted merge, reconcile the branch metadata on dev.