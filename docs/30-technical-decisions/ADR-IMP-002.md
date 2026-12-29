# ADR-IMP-002 — Civitai ImportItem Is a Complete Image Set

- Status: Accepted
- Date: 2026-12-29 (documented from prior owner decisions)
- Related requirements: REQ-CIV-001..004, REQ-CIV-008

## Context

The archive stores image assets in parallel directories. Full images may be omitted to save space; thumbnails remain the normal gallery asset. JSON metadata is required for every gallery image.

Treating every file as an independent import item would create orphan thumbnails, duplicate rows, and conflicts that do not apply consistently to companion files.

## Decision

One ImportItem represents:
1. one required source Thumbnail;
2. one required matching source Metadata JSON;
3. one optional source Full image.

Thumbnail drives discovery and item identity. Metadata and Full are companions, never separate items. The absence of Full does not invalidate the item. Missing Metadata does invalidate it and must be reported before execution.

## Consequences

- Conflict handling applies to the whole set.
- Staging and rollback must cover all destination components.
- Destination metadata naming must be derived from the image filename according to ADR-IMP-003.
- Gallery loading must fall back to Thumbnail when Full is absent.
- Schema and gallery code must represent Full as optional (OPEN-IMP-005).

## Validation

See S6.11-T01 and S6.12-T01.
