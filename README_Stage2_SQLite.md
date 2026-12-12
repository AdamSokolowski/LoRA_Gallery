# LoRA_Gallery – Stage 2: SQLite

This update builds on the Stage 1 WPF/.NET 10 project and adds the first version of the local SQLite database.

## What changed

- Creates `gallery.db` directly inside `Gallery_Path` on application startup.
- Creates/upgrades schema version 1 using `PRAGMA user_version`.
- Enables foreign-key enforcement, WAL journaling and a busy timeout.
- Does not scan the library folders and does not import, move, rename or rewrite image files or metadata JSON.
- Adds the configurable `LoraSubfolders` setting. Empty values mean the root of `ComfyUiLoraPath`.
- Preserves existing `LoraSubfolders` values when repairing directory settings.

## SQLite schema v1

- `Images` – image identity, source/storage mode, relative library paths, optional original Link target, availability, SHA-256, file attributes and searchable metadata cache.
- `LoraModels` / `LoraVersions` – CivitAI model and version records, including `baseModel`, version JSON information and safetensors location.
- `ImageLoraVersions` – many-to-many image-to-LoRA-version relationship.
- `Tags` / `ImageTags` – normalized tags.
- `Collections` / `CollectionImages` – user collections and their image membership/order.
- `ImportJobs` / `ImportItems` – durable import job and issue/conflict queue groundwork.

The image metadata JSON remains the source of truth. SQLite fields such as prompt, seed and sampler are intended as an index/cache and can be rebuilt from JSON later. `Sha256` is indexed but not unique, so this schema does not force a duplicate-resolution policy.

## Settings example

```json
{
  "GalleryPath": "D:\\LoRA_Gallery",
  "ComfyUiLoraPath": "D:\\ComfyUI\\models\\loras",
  "LoraSubfolders": {
    "SDXL 1.0": "xl",
    "Illustrious": "il",
    "Anima": "anima",
    "SD 1.5": ""
  }
}
```

## Notes

The project targets `net10.0-windows`. Package versions in this update are `Microsoft.Data.Sqlite` 10.0.0 and `SQLitePCLRaw.lib.e_sqlite3` 3.53.3. The latter is kept at the version selected for this project.
