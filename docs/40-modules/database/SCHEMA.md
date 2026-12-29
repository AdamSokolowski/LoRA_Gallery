# SQLite Schema v1

Source: Services/DatabaseService.cs at inspected main HEAD 9ec2ff332d1e0f66a87c35093dd1de8d0b1566e4.

## Initialization

DatabaseService initializes Gallery_Path/gallery.db. It enables foreign keys, busy timeout, WAL journaling, and synchronous=NORMAL. Schema version is read from PRAGMA user_version. Current schema version is 1. A database with a newer version is rejected; version 0 creates schema v1 in a transaction.

SqliteConnectionFactory opens a configured ReadWrite connection, enables foreign keys and sets busy_timeout=5000.

## Tables

| Table | Role | Primary key |
|---|---|---|
| LoraModels | Civitai model records | INTEGER AUTOINCREMENT |
| LoraVersions | model versions and safetensors metadata | INTEGER AUTOINCREMENT |
| Images | image index and metadata cache | TEXT |
| ImageLoraVersions | image-to-version junction | composite |
| Tags | normalized tags | INTEGER AUTOINCREMENT |
| ImageTags | image-to-tag junction | composite |
| Collections | named collections | INTEGER AUTOINCREMENT |
| CollectionImages | collection membership/order | composite |
| ImportJobs | import batch/status | TEXT |
| ImportItems | per-item plan/status/issues | TEXT |

## Important columns and constraints

- Images.Id is TEXT PRIMARY KEY.
- Images.SourceType is restricted to Local or Civitai.
- Images.StorageMode is restricted to Move, Link, or CivitaiArchive.
- Images.FullRelativePath is TEXT NOT NULL UNIQUE.
- Images.MetadataRelativePath and ThumbnailRelativePath are nullable.
- Images.IsAvailable is an integer boolean.
- LoraVersions references LoraModels with ON DELETE CASCADE.
- ImageLoraVersions references Images and LoraVersions with cascade.
- ImageTags and CollectionImages are composite-key junction tables.
- ImportItems references ImportJobs with ON DELETE CASCADE.
- Several timestamps are stored as TEXT; ImportRepository formats UTC DateTime using round-trip "O" format.

## Important open design question

The approved Civitai contract permits a missing Full file. However Images.FullRelativePath is NOT NULL in schema v1. Before image-index integration, decide whether the field stores the effective display path (Thumbnail when Full is missing), whether schema v2 makes it nullable/adds an explicit Full path, or whether another explicit representation is adopted. Record the decision as an ADR and add a migration/test.

Do not modify schema casually. Version changes require a migration plan and backup/recovery tests.
