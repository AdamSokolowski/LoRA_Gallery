# Build and Run

## Prerequisites

- Windows 10/11.
- .NET 10 SDK.
- Visual Studio or VS Code with C# tooling.
- Microsoft Edge WebView2 Runtime.

## Commands

From the repository root:

~~~powershell
dotnet restore
dotnet build
dotnet run
~~~

For a clean verification, record the branch and commit SHA before building. Do not report the build as verified until the owner has run it or a reproducible CI build is available.

## First launch

The application loads settings.json from the executable directory. If no settings file exists, SetupWindow requests Gallery_Path and ComfyUI_LoRA_Path. The configured directories must exist and be accessible. The database is created at Gallery_Path/gallery.db.

## Safe test setup

Use disposable test directories for source and destination. Never run destructive Move/Replace tests against the user's live archive or production ComfyUI folder. Back up sample data before conflict/rollback testing.

## Diagnostics

Record:
- branch and commit SHA;
- dotnet --info;
- full build output;
- test scenario IDs;
- source/destination folder trees before and after;
- relevant ImportJobs/ImportItems rows;
- exact error text and stack trace when a test fails.
