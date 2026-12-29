# Import Conflict Resolution

## Supported decisions

The current service defines:
- Skip: mark the item Skipped.
- Replace: mark the item Planned with Resolution=Replace; executor backs up existing destination members before committing new files.
- ManualRename: validate a safe base name, ensure the destination set is not reserved, then update planned paths.
- AddIndex: find the first available indexed name and update the planned paths.

The conflict window displays existing and imported previews and offers the four decisions. For DuplicateInBatch, the service attempts to use the earlier item's source path as the existing preview because no destination file may exist yet.

## Destination set

A set consists of Full (or Local shortcut), Metadata, and Thumbnail outputs. Reservations consider planned paths and the .lnk form of Full for Local Link mode.

## Current naming defect

ApplyResolvedBaseName currently builds metadata as baseName + ".json". DestinationSetReservedByAnotherItem does the same. This is correct for the current Local convention but not for Civitai preferred naming. Civitai conflict resolution must preserve the complete image filename before the appended .json suffix (ADR-IMP-003).

## Current risk areas to verify

- AddIndex must reserve names across all not-skipped items in the same batch.
- Replace must preserve and restore every existing set member if a later commit operation fails.
- Local Link must consider both the shortcut path and any conflicting actual Full file.
- Civitai items without Full still need a deterministic logical set; do not require a physical Full file to be present.
- Preview selection must use an existing source image where the destination item is only a DuplicateInBatch reservation.

Related tests: S6.5-T01, S6.6-T01, S6.8-T01, S6.12-T01.
