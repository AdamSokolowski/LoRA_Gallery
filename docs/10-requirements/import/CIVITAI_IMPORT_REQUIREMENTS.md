# Civitai Archive Import Requirements

This document defines the approved Civitai image and archive-level model import contract.

## Archive image structure

~~~text
<ArchiveRoot>/
  <LoRA-name>.safetensors
  <LoRA folder>/
    <LoRA-name>.safetensors.json
    Images/
      Full/        # optional
      Metadata/    # required companions for image import
      Thumbnails/ # primary image source
~~~

Archive nesting may contain multiple LoRA folders. Preserve each relative LoRA folder identity in the Gallery destination.

## Approved image-set requirements

### REQ-CIV-001 — Thumbnail is the primary source
Each importable image is discovered from Images/Thumbnails.

### REQ-CIV-002 — Metadata is mandatory for image import
Every supported Thumbnail must have a matching JSON metadata companion. If absent, that image set is incomplete and is not imported.

### REQ-CIV-003 — Full is optional
Full may be absent. If present, copy it; do not generate or synthesize a replacement Full file.

### REQ-CIV-004 — One item per image set
One ImportItem represents exactly one Thumbnail + its required image JSON + optional Full.

### REQ-CIV-005 — Preferred JSON naming
For image_001.jpeg, the preferred Metadata companion is image_001.jpeg.json.

### REQ-CIV-006 — Legacy source compatibility
A legacy image_001.json may be accepted when image_001.jpeg.json is absent. New destination naming retains the complete image filename before .json.

### REQ-CIV-007 — Source immutability and copy-only development workflow
During development and acceptance testing, Civitai import is copy-only. No source archive file is moved, deleted, renamed, or rewritten. A future move mode requires a separate approved requirement and explicit user-facing behavior.

### REQ-CIV-008 — Missing Full fallback
When Full is absent, the future gallery must use the corresponding Thumbnail for full-size display. This is a gallery requirement.

## Archive-level model and sidecar requirements

### REQ-CIV-009 — Copy model independently to ComfyUI
If the matching .safetensors model exists and a Base Model mapping is available, copy the model to ComfyUiLoraPath/<mapped folder>/. Preserve its filename. The model copy is independent of sidecar preservation.

### REQ-CIV-010 — Preserve an existing sidecar independently in Gallery
If the matching .safetensors.json sidecar exists, copy it to GalleryPath/Civitai Archive/<LoRA folder>/. Preserve its complete filename. Copy no sidecar into ComfyUI. Sidecar preservation does not require the .safetensors model to exist or the sidecar JSON to be valid.

### REQ-CIV-011 — Archive-level processing and source immutability
Process each LoRA folder once per archive import, regardless of image ImportItem count. Copy model and sidecar independently. Keep every Civitai source file unchanged.

### REQ-CIV-012 — Base Model resolution and fallback
Resolve Base Model in this order:
1. Use a non-empty top-level baseModel string from a valid sidecar.
2. If the sidecar is missing, invalid JSON, or has no usable baseModel, scan the LoRA's imported image Metadata companions in deterministic ordinal path order and use the first valid model.baseModel string.
3. If no usable value is found, report a warning and do not copy the model. An existing sidecar is still preserved independently.

A missing sidecar is reported as a warning when image metadata supplies the model Base Model and the model can be copied. An invalid or incomplete existing sidecar is also reported as a warning when image metadata supplies a fallback; the sidecar itself is still copied.

### REQ-CIV-013 — Unknown Base Model mapping UI
When a usable Base Model value has no LoraSubfolders entry, show a dialog offering:
- an existing configured subfolder,
- the ComfyUI root (empty mapping),
- a new relative subfolder name/path,
- skipping the model import.

Persist the chosen folder in LoraSubfolders under the discovered Base Model key. Skip means the model is not copied; an existing sidecar remains preserved. Do not silently guess a folder.

### REQ-CIV-014 — Safe paths and destination conflicts
Reject absolute, rooted, or traversal-containing new folder values, including '.' and '..' path segments. Resolve the final model destination and verify it remains within ComfyUiLoraPath. Never silently overwrite a different destination file. Identical destination content is idempotent; different content is a model-level failure. Sidecar and model conflicts are independent and must not cause the other asset to be discarded.

### REQ-CIV-015 — Copy-only transfer and recoverability
Model and sidecar destinations are committed independently. A missing model must not prevent sidecar copy; a missing sidecar must not prevent model copy when metadata fallback is available. Civitai source files remain unchanged. Identical destination files are accepted; differing destination content is preserved and reported without overwrite.

Tests: S6.13-T01 and S6.13-T02.

Status: Approved; implementation and owner verification are in progress on feature/stage-6.13-safetensors-transfer.
