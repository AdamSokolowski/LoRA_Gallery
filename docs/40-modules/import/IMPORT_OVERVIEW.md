# Import Module Overview

## Current source files

- Views/ImportWindow.xaml(.cs): source selection, options, planning, conflict dialog, execution report.
- Views/ResolveConflictsWindow.xaml(.cs): conflict preview and Skip/Replace/Manual Rename/Add Index actions.
- Models/ImportPlanOptions.cs, ImportPlanResult.cs, ImportExecutionResult.cs: contracts.
- Models/ImportJobRecord.cs and ImportItemRecord.cs: persistent records.
- Services/ImportPlanningService.cs: discovery, companion search, destination plan, initial conflicts.
- Services/ImportConflictResolutionService.cs: persisted conflict decisions and destination reservations.
- Services/ImportExecutionService.cs: staged file execution, commit/rollback, final statuses.
- Repositories/ImportRepository.cs: SQLite persistence.

## Current UI flow

ImportWindow sets SourceType to Local or Civitai. Civitai mode uses ImportMode Archive and hides Local target behavior. Local mode exposes Files/Directory and Move/Link. Start creates ImportPlanOptions, calls CreatePlan, opens the conflict dialog when needed, then calls ExecuteJobDetailed on a worker task and displays imported/failed/skipped counts and errors.

## Current planner behavior

Local enumeration selects supported image extensions from files or recursively enumerates the selected directory. Default destination is Gallery_Path/Local/IMAGES_DB/{Full,Metadata,Thumbnails}.

Civitai enumeration searches recursively for directories named Thumbnails whose parent is Images or IMAGES_DB. It creates one source record per supported image in Thumbnails, requires a matching metadata companion, and looks for an optional Full companion. The destination is Gallery_Path/Civitai Archive/<relative LoRA path>/Images/{Full,Metadata,Thumbnails}.

## Current execution behavior

The executor creates a unique .import-staging-* directory beside the destination set, with separate Full, Metadata, and Thumbnails staging directories. It prepares the source-specific assets, checks collisions, optionally backs up existing destination files for Replace, commits staged files, and attempts rollback on failure.

For Local, it copies or creates a shortcut, writes {} metadata, generates a JPEG thumbnail (maximum 300 pixels per side), and removes the source only after commit in Move mode.

For Civitai, it stages the Thumbnail, matching Metadata JSON, and optional Full, commits the complete image set, and then removes those source files. If destination commit fails, the image-set sources remain.

## Current limitations and issues

- Civitai destination metadata name is currently generated using Path.ChangeExtension and loses the image extension.
- Conflict rename/AddIndex regenerates metadata name using baseName + ".json", also losing the image extension for Civitai.
- Stage 6.13 moves each `.safetensors` once to ComfyUI using sidecar `baseModel`; the `.safetensors.json` sidecar is moved separately into the Gallery archive LoRA folder and is never placed in ComfyUI. Source deletion follows destination commit; conflicting/failed assets remain at source.
- Completed items are not added to the Images table by the inspected executor.
- Current schema does not cleanly express missing Full.
- MainWindow gallery fallback is not implemented.

See [Project State](../../00-overview/PROJECT_STATE.md).
