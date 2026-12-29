# Application Structure

## Technology

- Windows desktop application.
- .NET 10, target framework net10.0-windows.
- WPF interface.
- WebView2 component embedded in the main window.
- SQLite via Microsoft.Data.Sqlite and SQLitePCLRaw.

## Current layers

| Layer | Responsibility | Main locations |
|---|---|---|
| Application startup | Load/validate settings, initialize DB, create main window | App.xaml.cs |
| Views | WPF UI and event handling | Views/, MainWindow.xaml |
| Models | Settings, records, criteria, plan/result contracts | Models/ |
| Services | Startup/database, planning, conflict resolution, execution | Services/ |
| Repositories | Parameterized SQLite access | Repositories/ |

## Import dependency flow

MainWindow constructs SqliteConnectionFactory, ImportRepository, ImportPlanningService, ImportConflictResolutionService, and ImportExecutionService, then injects them into ImportWindow. The UI creates an ImportPlanOptions object. The planner discovers source image sets and persists the job/items through ImportRepository. The conflict service reads and updates item decisions. The executor reads the persisted plan and performs file operations.

## Implemented versus planned

The current MainWindow.xaml.cs uses WebView2 to show a welcome/placeholder panel and opens the import workflow. The planned gallery and metadata-driven browsing pipeline are not yet implemented in the inspected snapshot.

See [Source Code Map](SOURCE_CODE_MAP.md) for file-level navigation.
