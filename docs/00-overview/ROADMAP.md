# Roadmap

This is a work-oriented roadmap, not a claim that every item is implemented.

## Stage 6 — Import Engine

- [x] Import job/item persistence exists.
- [x] Local and Civitai planning paths are separate.
- [x] Skip, Replace, Manual Rename, and Add Index are represented in code.
- [x] Staged per-item execution and rollback logic exist.
- [ ] Correct Civitai destination JSON naming across planning, conflict resolution, and execution.
- [x] Copy Civitai `.safetensors` to the mapped ComfyUI subfolder and preserve `.safetensors.json` in the Gallery archive (Stage 6.13 implementation; verification pending).
- [ ] Decide how schema v1 represents a Civitai item with no Full image.
- [ ] Persist successful imports in the Images index.
- [ ] Re-run Stage 6 acceptance/regression tests on current HEAD.

## Gallery

- [ ] Implement gallery loading/indexing from metadata JSON and SQLite.
- [ ] Display Thumbnail by default.
- [ ] Open Full when available; fall back to Thumbnail otherwise.
- [ ] Add image details, navigation, and search/filter integration.

## Database-backed user features

- [ ] Reconcile SQLite index against image files and JSON.
- [ ] Complete tag, collection, and image-to-LoRA workflows in the UI.
- [ ] Add stale-path and missing-file handling.

## Release hardening

- [ ] Add automated tests where practical.
- [ ] Add recovery/diagnostics for interrupted imports.
- [ ] Document backup/migration behavior and release checklist.
