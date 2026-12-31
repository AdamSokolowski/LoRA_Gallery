# Import Execution Pipeline

## Current algorithm

1. Load job and items from ImportRepository and mark the job Running.
2. Process each Planned image ImportItem using its Local or Civitai preparation path.
3. Stage image outputs and apply the item's conflict resolution.
4. Commit image outputs; restore backups on failure.
5. For Civitai, group image items by source LoRA folder and process each archive-level model/sidecar asset once.
6. Finish the job with image counts plus archive-level model/sidecar failures and warnings.

## Local preparation

- Local Move stages by copying the source and deletes it only after successful destination commit.
- Local Link creates a Windows shortcut.
- Metadata is initialized to {}.
- Thumbnail is generated as JPEG at up to 300 x 300 pixels, retaining aspect ratio.

## Civitai image preparation

- The source path is the primary Thumbnail.
- Metadata is found in the sibling Images/Metadata folder; preferred source companion is <image filename>.json.
- Full is searched in Images/Full and is optional.
- All Civitai image assets are copied; source is untouched.

## Stage 6.13 — Independent archive-level model and sidecar handling

For each unique source LoRA folder:
1. If its .safetensors.json sidecar exists, copy it independently to the matching Gallery archive LoRA folder. Do this even if the model is missing or the sidecar JSON cannot be parsed. Never put the sidecar in ComfyUI.
2. If the .safetensors model is absent, report a warning and finish the model branch without undoing sidecar preservation.
3. Resolve Base Model from a valid sidecar top-level baseModel string. If unavailable, scan image Metadata companions for the same LoRA in deterministic ordinal path order and use the first valid model.baseModel string.
4. If no Base Model can be resolved, warn and skip model copy.
5. If the Base Model mapping is unknown, synchronously ask the UI to show the mapping dialog. The user can choose an existing configured folder, ComfyUI root, a new relative subfolder, or skip. Persist a selected mapping in settings.json.
6. Validate the selected mapping and ensure the final path is inside ComfyUiLoraPath.
7. Copy the model independently to the mapped ComfyUI folder.

For each asset, an identical existing destination is an idempotent no-op. A different existing destination is never overwritten and is reported independently. Civitai source files are copy-only and remain unchanged.

## Important boundaries

- Image ImportItem success/failure remains independent of archive-level model and sidecar outcomes.
- Missing model, missing sidecar, invalid sidecar JSON, or missing sidecar baseModel do not automatically block the other asset.
- Local Move behavior is a separate Local-source option and does not change the Civitai copy-only contract.
- Database registration of imported images is not yet performed by this executor.
