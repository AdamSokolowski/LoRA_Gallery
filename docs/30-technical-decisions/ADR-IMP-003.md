# ADR-IMP-003 — Civitai Metadata Filename Preserves Image Extension

- Status: Accepted
- Date: 2026-12-29
- Related requirements: REQ-CIV-005, REQ-CIV-006

## Context

The Civitai archive uses metadata files whose names append .json to the complete image filename. For example, image_001.jpeg is paired with image_001.jpeg.json. Replacing the image extension with .json creates image_001.json and loses the original image extension. That may be supported as a legacy source convention, but it is not the preferred destination convention.

## Decision

For a thumbnail named image_001.jpeg:
- preferred source metadata: Metadata/image_001.jpeg.json;
- legacy source metadata may be accepted: Metadata/image_001.json;
- new destination metadata must be Metadata/image_001.jpeg.json.

The same naming rule must be respected by planning, manual rename, Add Index, destination reservation, execution staging, and final copy. Local import naming remains unchanged and uses <base-name>.json.

## Consequences

- A single generic base-name + ".json" helper is insufficient unless it knows the source type and desired naming convention.
- Conflict rename must preserve/compose the metadata suffix correctly for Civitai.
- Regression tests must verify the result after conflict decisions, not only the initial plan.

## Validation

See S6.11-T02 and S6.12-T01.

## Current implementation gap

The inspected main source violates this decision: ImportPlanningService uses Path.ChangeExtension(..., ".json") and ImportConflictResolutionService uses baseName + ".json". OPEN-IMP-001 remains open.
