# Stage 6 — Import Engine

Stage 6 establishes a persisted import workflow for Local and Civitai Archive sources, including planning, conflicts, staged execution, and outcome reporting.

## Stage map

- [Stage 6.1: Import job and item records](Stage_6.1.md)
- [Stage 6.2: Import persistence operations](Stage_6.2.md)
- [Stage 6.3: Import planning](Stage_6.3.md)
- [Stage 6.4: Initial import execution](Stage_6.4.md)
- [Stage 6.5: Conflict resolution model and service](Stage_6.5.md)
- [Stage 6.6: Replace with backup and rollback](Stage_6.6.md)
- [Stage 6.7: Batch duplicate conflict behavior](Stage_6.7.md)
- [Stage 6.8: Batch conflict preview and Add Index handling](Stage_6.8.md)
- [Stage 6.9: Initial Civitai Archive import support](Stage_6.9.md)
- [Stage 6.10: Civitai discovery and staging corrections](Stage_6.10.md)
- [Stage 6.11: Separate Local and Civitai image-set workflows](Stage_6.11.md)
- [Stage 6.12: Civitai metadata destination naming correction](Stage_6.12.md)
- [Stage 6.13: Civitai safetensors transfer to ComfyUI](Stage_6.13.md)

## Test catalog

Each scenario is an independent file with exact input/setup/operation/expected-output/assertions: see [Test Catalog](../../../50-testing/TEST_CATALOG.md) and the [tests directory](tests/).

## Current status

The current source contains import services and UI. Current known issues include Civitai destination metadata naming, missing safetensors transfer, missing Full schema representation, and no integration of completed imports into the Images index. See [Project State](../../../00-overview/PROJECT_STATE.md).

A historical Stage being described does not imply it is currently regression-tested.
