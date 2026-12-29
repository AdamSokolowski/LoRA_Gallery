# Data Flow

## Startup

1. App.OnStartup creates SettingsService.
2. SettingsService loads settings.json from the application base directory.
3. Existing GalleryPath and ComfyUiLoraPath are validated.
4. App.CurrentSettings is assigned.
5. DatabaseService initializes GalleryPath/gallery.db.
6. MainWindow is shown.

## Local import

1. ImportWindow obtains the selected files or directory.
2. It creates ImportPlanOptions with SourceType=Local, mode Files or Directory, target behavior Move or Link.
3. ImportPlanningService enumerates supported images and plans Full, Metadata, and Thumbnail destinations under Local/IMAGES_DB.
4. ImportRepository persists one ImportJobs row and one ImportItems row per selected image.
5. Conflicts are resolved via ImportConflictResolutionService and ResolveConflictsWindow.
6. ImportExecutionService prepares staged Full/shortcut, JSON, and generated thumbnail files; commits them; Move removes the source after commit.
7. ImportRepository records item and job statuses.

## Civitai Archive import

1. ImportWindow sets SourceType=Civitai and ImportMode=Archive.
2. Planner discovers Images/Thumbnails directories and image files.
3. Each Thumbnail must have a metadata companion; Full companion is optional.
4. Planner persists one item per Thumbnail image set under Gallery_Path/Civitai Archive/<LoRA>/Images.
5. Executor copies source Thumbnail and JSON, and copies Full if found.
6. Source archive files remain untouched.

## Current gaps

- Current main source's planned Civitai metadata destination strips the image extension, despite source companion discovery supporting appended .json.
- Current conflict renaming recreates metadata as <base>.json and also strips the extension.
- The import executor does not copy safetensors model files or their sidecars.
- Completed items are not inserted into the Images index in the inspected executor.
- The UI gallery fallback is not implemented.
