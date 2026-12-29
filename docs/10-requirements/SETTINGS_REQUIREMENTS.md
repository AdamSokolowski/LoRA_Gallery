# Settings and Path Requirements

### REQ-SET-001 — Settings location
settings.json is stored beside the application executable (AppContext.BaseDirectory).

### REQ-SET-002 — Required paths
GalleryPath and ComfyUiLoraPath are required. Existing configured directories are validated at startup; inaccessible/missing directories prompt reconfiguration rather than silently creating a replacement library.

### REQ-SET-003 — Database path
DatabasePath is derived as GalleryPath/gallery.db.

### REQ-SET-004 — Base Model folder mapping
LoraSubfolders maps a sidecar Base Model value to a subfolder under ComfyUiLoraPath. Current defaults:
- SDXL 1.0 -> xl
- Illustrious -> il
- Anima -> anima
- SD 1.5 -> empty string (ComfyUiLoraPath root)

The mapping is case-insensitive by default. A missing or unknown Base Model mapping requires an explicit policy; do not silently guess a directory.

Tests: S1-T01, S6.12-T02.

See [Settings Schema](../40-modules/settings/SETTINGS_SCHEMA.md).
