# Project State

> Source inspection date: 2026-12-29. Repository: AdamSokolowski/LoRA_Gallery, branch main.
> Inspected HEAD: 9ec2ff332d1e0f66a87c35093dd1de8d0b1566e4.
> Re-read current branch before implementation; this is a point-in-time snapshot.

## Current development area

**Stage 6 — Import Engine.** The import workflow exists in the inspected source. The gallery UI and integration from completed file imports into the Images SQLite index are not present in the inspected snapshot.

## Verification from owner reports

| Area | Status | Evidence |
|---|---|---|
| .NET 10 project and Stage 1–5 foundation | Build previously reported successful | Historical conversation; exact build commit not recorded |
| Stage 6.1–6.6 | Build previously reported successful | Owner confirmations; exact per-stage commit mapping not reconstructed |
| Stage 6.8 | Build previously reported successful and changes pushed | Owner confirmation |
| Local import | Tested successfully in a later round | Owner confirmation; detailed scenario/result should be copied into test record |
| Latest reported Civitai Archive run | Test failed | safetensors did not reach ComfyUI; JSON was image_001.json instead of image_001.jpeg.json |
| Inspected HEAD | Build/test not confirmed | Static source inspection only |

A prior successful build does not verify the current HEAD. Historical Stage notes are not substitutes for repeatable test evidence.

## Current source facts

- Target framework is net10.0-windows; WPF is enabled.
- Settings are loaded from settings.json beside the executable.
- gallery.db is located at Gallery_Path root.
- ImportWindow selects Local or Civitai.
- Local supports Files/Directory and Move/Link.
- Civitai planning scans Images/Thumbnails, requires a metadata companion, and treats Full as optional.
- Civitai execution copies Thumbnail and JSON, copies Full if found, and does not modify the source archive.
- Current executor does not copy .safetensors or .safetensors.json to ComfyUI.
- Current planner uses Path.ChangeExtension(..., ".json") for the planned Civitai metadata destination. For image_001.jpeg this yields image_001.json.
- Conflict rename/AddIndex also builds metadata as <base-name>.json, which loses the image extension for Civitai.
- ImportPlanOptions has no ComfyUI destination property.
- Images.FullRelativePath is NOT NULL in schema v1, although approved Civitai behavior allows missing Full.
- MainWindow remains placeholder content rather than a gallery.

## Open issues

| ID | Issue | Evidence / next action |
|---|---|---|
| OPEN-IMP-001 | Civitai metadata destination name drops the image extension | Planner and conflict resolver produce image_001.json. Fix all planning/rename/reservation/execution paths and add regression tests. |
| OPEN-IMP-002 | Civitai safetensors and sidecar are not copied to ComfyUI | Executor handles image sets only. Design archive-level model discovery, Base Model mapping, conflict/rollback, then implement. |
| OPEN-IMP-003 | Full-to-Thumbnail gallery fallback is absent | MainWindow is a placeholder. Implement in the gallery stage. |
| OPEN-IMP-004 | Completed imports are not registered in Images | Current executor updates ImportJobs/ImportItems only. Define DB registration/reconciliation. |
| OPEN-IMP-005 | Schema representation of missing Full is unresolved | FullRelativePath is NOT NULL. Decide whether to store the Thumbnail fallback there, alter schema, or add explicit availability. |
| OPEN-IMP-006 | Test evidence is not mapped precisely to current HEAD | Re-run build/scenarios against a named commit and record results. |

## Next work

1. Correct Civitai destination JSON naming end-to-end.
2. Add Civitai safetensors + sidecar copy to the configured ComfyUI directory, including Base Model subfolder mapping.
3. Test archive roots containing multiple LoRAs, optional Full, model-file conflicts, and source immutability.
4. Resolve the schema/gallery contract for Full-absent items.
5. Integrate successful imports with the Images index.
6. Re-run the relevant build and regression scenarios on the current branch.

## Update rule

After each meaningful milestone, record branch/commit, changed files, owner-reported build outcome, test IDs and actual outcomes, unresolved issues, and the next action. Do not mark code as verified merely because it was generated or committed.
