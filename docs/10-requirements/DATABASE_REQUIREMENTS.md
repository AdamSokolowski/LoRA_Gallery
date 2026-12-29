# Database Requirements

### REQ-DB-001 — Local SQLite database
The database is gallery.db directly under Gallery_Path and is initialized at application startup.

### REQ-DB-002 — Versioned schema
Use SQLite PRAGMA user_version to identify schema version. Reject a database whose schema version is newer than the application supports.

### REQ-DB-003 — Index, not metadata authority
Per-image metadata JSON is the authoritative source. SQLite stores searchable/indexed fields and relational links; it should be possible to rebuild/reconcile the index from files and JSON.

### REQ-DB-004 — Durable import history
Persist ImportJobs and ImportItems, including source type, paths, statuses, issues, decisions, timestamps, and summary.

### REQ-DB-005 — Full-absent representation
The data model must represent a Civitai image that has Thumbnail + JSON but no Full. The exact schema representation must be decided before gallery integration.

Status: REQ-DB-001..004 are implemented in schema/startup code but require current build verification. REQ-DB-005 is approved behavior with an open schema design issue.

See [Schema](../40-modules/database/SCHEMA.md) and OPEN-IMP-005.
