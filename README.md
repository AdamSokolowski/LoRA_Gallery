# LoRA_Gallery

A Windows desktop application for organizing, indexing, searching, and browsing LoRA-related generated images, with Local and Civitai Archive import workflows.

## Start here

- [Documentation index](docs/INDEX.md)
- [Project overview](docs/00-overview/PROJECT_OVERVIEW.md)
- [Current project state](docs/00-overview/PROJECT_STATE.md)
- [Working rules](AGENTS.md)

## Development

The project targets net10.0-windows and uses WPF. See [Build instructions](docs/30-development/BUILD.md) and [NuGet dependencies](docs/30-development/NUGET_DEPENDENCIES.md).

Use the context-recovery order in AGENTS.md before changing code. Requirements define intended behavior, module documents describe the inspected implementation, and test files record expected and observed behavior separately.

## Current implementation boundary

The inspected main snapshot contains the application shell, settings, SQLite schema/repositories, and an import-planning/execution workflow. The main-window gallery remains a placeholder in that snapshot. See Project State for known issues and verification status.
