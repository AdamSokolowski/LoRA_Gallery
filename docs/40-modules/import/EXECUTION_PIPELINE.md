# Import Execution Pipeline

## Current algorithm

1. Load job and items from ImportRepository.
2. Mark job Running.
3. Skip any item whose status is not Planned.
4. Normalize source and destination paths and verify the source exists.
5. Create a unique staging directory with separate Full, Metadata, and Thumbnails subdirectories.
6. Prepare Local or Civitai output files.
7. Create destination directories.
8. For Replace, move existing destination files to a backup directory; otherwise reject collisions.
9. Move staged outputs into final destination paths.
10. For Local Move only, delete the original source after successful destination commit.
11. On exception, delete committed outputs and restore backup entries in reverse order.
12. Update item status and finish the job with counts and a summary.

## Local preparation

- Move behavior still stages by copying the source; source deletion occurs after destination commit.
- Link behavior creates a Windows shortcut to the original.
- Metadata is initialized to {}.
- Thumbnail is generated as JPEG at up to 300 x 300 pixels, retaining aspect ratio.

## Civitai preparation

- The source path is the primary Thumbnail.
- Metadata is found in the sibling Images/Metadata folder. Preferred source companion search checks <image filename>.json first, then legacy replaced-extension names and flat variants.
- Full is searched in Images/Full and is optional.
- All source assets are copied; source is untouched.

## Important implementation gaps

The prepared destination metadata filename is taken from the plan, so the planner's current incorrect name propagates to execution. Conflict resolution can also replace it with a base-name-only JSON path. Safetensors/model sidecar transfer is not part of this executor. Database registration of the imported image is not performed here.

Review rollback behavior carefully when adding more than one artifact per archive/LoRA. A Civitai model file plus sidecar should be part of a defined recoverable model-level operation.

## Stage 6.13 — Archive-level model transfer

After image ImportItems are processed, the executor groups Civitai items by their source LoRA folder and processes each folder once. The matching model is expected beside the LoRA folder, named after that folder with the `.safetensors` suffix; the matching sidecar is inside the LoRA folder and retains the complete `.safetensors.json` filename.

The sidecar is copied to the corresponding Gallery archive LoRA destination. The model alone is copied to `ComfyUiLoraPath` plus the case-insensitive `baseModel` mapping from `AppSettings.LoraSubfolders`. The sidecar is never copied to ComfyUI. Both outputs are staged before commit; identical existing files are idempotent, while different existing content is an explicit model-level failure. See [ADR-IMP-005](../../30-technical-decisions/ADR-IMP-005.md).

## Stage 6.13 — Archive-level model transfer

After image ImportItems are processed, the executor groups Civitai items by their source LoRA folder and processes each folder once. The matching model is expected beside the LoRA folder, named after that folder with the `.safetensors` suffix; the matching sidecar is inside the LoRA folder and retains the complete `.safetensors.json` filename.

The sidecar is copied to the corresponding Gallery archive LoRA destination. The model alone is copied to `ComfyUiLoraPath` plus the case-insensitive `baseModel` mapping from `AppSettings.LoraSubfolders`. The sidecar is never copied to ComfyUI. Both outputs are staged before commit; identical existing files are idempotent, while different existing content is an explicit model-level failure. See [ADR-IMP-005](../../30-technical-decisions/ADR-IMP-005.md).
