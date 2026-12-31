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
Full may be absent. If present, move it; do not generate or synthesize a replacement Full file.

### REQ-CIV-004 — One item per image set
One ImportItem represents exactly one Thumbnail + its required image JSON + optional Full.

### REQ-CIV-005 — Preferred JSON naming
For image_001.jpeg, the preferred Metadata companion is image_001.jpeg.json.

### REQ-CIV-006 — Legacy source compatibility
A legacy image_001.json may be accepted when image_001.jpeg.json is absent. New destination naming retains the complete image filename before .json.

### REQ-CIV-007 — Civitai source transfer
Civitai import moves source image assets, model files, and sidecars to their approved destinations. Source deletion is allowed only after the corresponding destination has been committed and verified. Local import behavior remains independent.

### REQ-CIV-008 — Missing Full fallback
When Full is absent, the future gallery must use the corresponding Thumbnail for full-size display. This is a gallery requirement.

## Archive-level model and sidecar requirements

### REQ-CIV-009 — Move model independently to ComfyUI
If the matching .safetensors model exists and a Base Model mapping is available, move the model to ComfyUiLoraPath/<mapped folder>/. Preserve its filename. The model transfer is independent of sidecar preservation.

### REQ-CIV-010 — Move an existing sidecar independently to Gallery
If the matching .safetensors.json sidecar exists, move it to GalleryPath/Civitai Archive/<LoRA folder>/. Preserve its complete filename. Move no sidecar into ComfyUI. Sidecar transfer does not require the .safetensors model to exist or the sidecar JSON to be valid.

### REQ-CIV-011 — Archive-level processing
Process each LoRA folder once per archive import, regardless of image ImportItem count. Move model and sidecar independently. Keep each source asset until its destination transfer has completed.

### REQ-CIV-012 — Base Model resolution and fallback
Resolve Base Model in this order:
1. Use a non-empty top-level baseModel string from a valid sidecar.
2. If the sidecar is missing, invalid JSON, or has no usable baseModel, scan the LoRA's imported image Metadata companions in deterministic ordinal path order and use the first valid model.baseModel string.
3. If no usable value is found, report a warning and do not move the model. An existing sidecar is still moved independently.

A missing sidecar is reported as a warning when image metadata supplies the model Base Model and the model can be moved. An invalid or incomplete existing sidecar is also reported as a warning when image metadata supplies a fallback; the sidecar itself is still moved.

### REQ-CIV-013 — Unknown Base Model mapping UI
When a usable Base Model value has no LoraSubfolders entry, show a dialog offering:
- an existing configured subfolder,
- the ComfyUI root (empty mapping),
- a new relative subfolder name/path,
- skipping the model import.

Persist the chosen folder in LoraSubfolders under the discovered Base Model key. Skip means the model is not moved; an existing sidecar is still moved independently. Do not silently guess a folder.

### REQ-CIV-014 — Safe paths and destination conflicts
Reject absolute, rooted, or traversal-containing new folder values, including '.' and '..' path segments. Resolve the final model destination and verify it remains within ComfyUiLoraPath. Never silently overwrite a different destination file. Identical destination content is idempotent; different content is a model-level failure. Sidecar and model conflicts are independent and must not cause the other asset to be discarded.

### REQ-CIV-015 — Independent move and recoverability
Model and sidecar destinations are committed independently. A missing model must not prevent sidecar transfer; a missing sidecar must not prevent model transfer when metadata fallback is available. Identical destination files are accepted and the matching source may then be removed. Differing destination content is preserved and reported without overwrite; its source remains in place.

### REQ-CIV-016 — Commit-before-delete guarantee
For each image set, commit Thumbnail, Metadata, and optional Full destinations before deleting any corresponding source file. For model and sidecar, verify the destination before deleting the source. If destination commit or compatibility validation fails, retain that source. If source deletion fails after a successful destination commit, keep the destination, retain the source, and report a warning; do not roll back a valid destination.

Tests: S6.13-T01, S6.13-T02, and S6.13-T03.

Status: Approved; implementation and owner verification are in progress on feature/stage-6.13-safetensors-transfer.
