# Project Overview

## Purpose

LoRA_Gallery is a Windows desktop application intended to organize and browse images associated with Stable Diffusion/ComfyUI LoRAs. The design combines images from a user-managed Local collection and a Civitai Archive, preserves image metadata, connects images with LoRA versions, and provides searchable gallery features.

## Main concepts

- Gallery_Path: application-managed library root. SQLite is stored here.
- ComfyUI_LoRA_Path: existing ComfyUI LoRA model directory.
- Local: images imported from user-selected files or directories.
- Civitai Archive: archive containing LoRA metadata and image folders.
- Full / Metadata / Thumbnails: related image-set directories.
- Image metadata JSON: authoritative per-image metadata.
- SQLite: searchable index and relational data store.
- Import Job: one user-initiated batch containing one or more Import Items.

## Planned capabilities

1. Configure library and ComfyUI locations.
2. Import Local files/directories by Move or Link.
3. Import Civitai image sets without modifying the source archive.
4. Resolve destination conflicts at image-set level.
5. Browse thumbnails and open Full, falling back to Thumbnail when Full is absent.
6. Search and filter by metadata, tags, collections, and LoRA relationships.
7. Track LoRA models, versions, and safetensors files.

## Current implementation boundary

The inspected main snapshot contains .NET 10 WPF startup/settings validation, SQLite schema v1, repositories for images/LoRA/tags/collections/search/import jobs, import planning/conflict resolution/staged execution, and import windows.

The inspected MainWindow.xaml.cs renders a placeholder WebView2 page and opens the import window. It does not yet implement the planned gallery UI, metadata-driven gallery loading, or Full-to-Thumbnail display fallback. The inspected import executor does not insert completed imports into the Images table.

## Design constraints

- Keep Local and Civitai workflows separate.
- Keep Civitai archive files immutable.
- Use explicit conflict decisions.
- Avoid partial destination image sets after failure.
- Keep requirements, implementation, and test status distinct.
- See [Project State](PROJECT_STATE.md) for current evidence and open issues.
