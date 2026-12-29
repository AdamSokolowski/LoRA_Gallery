# Source Code Map

Use this map to avoid broad repository reads. Fetch the exact source file and its relevant callers.

## Startup and configuration

- App.xaml.cs — startup orchestration and App.CurrentSettings.
- Models/AppSettings.cs — GalleryPath, ComfyUiLoraPath, LoraSubfolders, derived DatabasePath.
- Services/SettingsService.cs — settings file load/save and directory validation.
- Views/SetupWindow.xaml(.cs) — first-run/reconfiguration UI.

## Database

- Services/DatabaseService.cs — schema v1 creation and PRAGMA setup.
- Services/SqliteConnectionFactory.cs — configured SQLite connection creation.
- Repositories/ — SQL repositories.
- Models/*Record.cs — data transfer/record objects.
- Canonical schema description: docs/40-modules/database/SCHEMA.md.

## Import

- Views/ImportWindow.xaml(.cs) — source type/mode, path selection, plan and execution orchestration.
- Views/ResolveConflictsWindow.xaml(.cs) — conflict decision UI and previews.
- Models/ImportPlanOptions.cs — planner inputs.
- Models/ImportPlanResult.cs — job/items plan result.
- Models/ImportJobRecord.cs and ImportItemRecord.cs — persisted import records.
- Services/ImportPlanningService.cs — source enumeration, companion discovery, destination planning, initial conflict detection.
- Services/ImportConflictResolutionService.cs — Skip/Replace/ManualRename/AddIndex and path reservations.
- Services/ImportExecutionService.cs — staging, file preparation, commit/rollback, final statuses.
- Repositories/ImportRepository.cs — persistence of import jobs/items.

## Known cross-file change areas

- Civitai metadata naming: ImportPlanningService, ImportConflictResolutionService, ImportExecutionService, and tests.
- Safetensors transfer: AppSettings, ImportPlanOptions or an archive-level model plan contract, planning/execution services, conflict policy, and tests.
- Missing Full support: schema representation, image record/path resolver, gallery loading/display code, and tests.
- Import-to-index integration: ImportExecutionService or a dedicated post-commit service, ImageRepository, JSON metadata parsing, and transaction/recovery policy.
