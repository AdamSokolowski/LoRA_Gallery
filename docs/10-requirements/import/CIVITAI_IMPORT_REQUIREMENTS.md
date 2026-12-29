# Civitai Archive Import Requirements

This document defines the approved image archive contract. Safetensors/model-file transfer is an additional archive-level requirement and is described separately below.

## Archive image structure

A LoRA folder is expected to contain an Images directory with related subdirectories:

~~~text
<ArchiveRoot>/
  <LoRA folder>/
    <LoRA-name>.safetensors
    <LoRA-name>.safetensors.json
    Images/
      Full/        # optional
      Metadata/    # required companions
      Thumbnails/ # primary image source
~~~

Archive nesting may contain multiple LoRA folders. The selected root can be an archive root, a LoRA folder, or an Images/Thumbnails folder if the UI permits that selection. Preserve the relative LoRA folder identity in the destination.

## Approved image-set requirements

### REQ-CIV-001 — Thumbnail is the primary source
Each importable image is discovered from Images/Thumbnails. Full is not the primary discovery source.

### REQ-CIV-002 — Metadata is mandatory
Every supported Thumbnail must have a matching JSON metadata companion. If a thumbnail has no companion JSON, the image set is incomplete and must not be imported as a separate partial item.

### REQ-CIV-003 — Full is optional
The Full image may be absent. Its absence does not block import. If present, copy it; do not generate or synthesize a replacement Full file.

### REQ-CIV-004 — One item per image set
One ImportItem represents exactly one Thumbnail + its required JSON + optional Full. JSON files and Full files must not become independent ImportItems.

### REQ-CIV-005 — Preferred JSON naming
For Thumbnail Images/Thumbnails/image_001.jpeg, the preferred source and destination JSON filename is Images/Metadata/image_001.jpeg.json. The complete image filename, including extension, is retained before the .json suffix.

### REQ-CIV-006 — Legacy source compatibility
A legacy JSON name such as image_001.json may be accepted as a source companion if the preferred image_001.jpeg.json is absent. New destination naming must follow REQ-CIV-005.

### REQ-CIV-007 — Source immutability
Civitai Archive source files are never moved, deleted, renamed, or rewritten during import.

### REQ-CIV-008 — Missing Full fallback
When Full is absent, the gallery must use the corresponding Thumbnail for full-size display. This is a gallery requirement; current main snapshot does not yet implement the gallery.

Tests: S6.9-T01, S6.11-T01, S6.11-T02, S6.12-T01.

## Archive-level model file requirement

### REQ-CIV-009 — Copy LoRA model and sidecar to ComfyUI
For each imported LoRA folder, copy the matching .safetensors file and its .safetensors.json sidecar to the configured ComfyUI_LoRA_Path. Do not move or alter the archive originals. Resolve the destination subfolder using the sidecar Base Model value and the configured LoraSubfolders mapping.

The expected target filename preserves the source filename. Conflicts, missing sidecars, unknown Base Model values, multiple matching files, and rollback behavior must be explicitly handled before this requirement is considered implemented.

Status: Approved intent; detailed conflict/selection policy and implementation are not yet completed. Tests: S6.12-T02.
