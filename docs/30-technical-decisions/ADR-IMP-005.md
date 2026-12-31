# ADR-IMP-005 — Independent Civitai model and sidecar import

- **Status:** Accepted
- **Date:** 2026-12-31
- **Related requirements:** REQ-CIV-007; REQ-CIV-009 through REQ-CIV-016; REQ-SET-004

## Context

A Civitai LoRA archive stores a .safetensors model beside its LoRA folder and a .safetensors.json sidecar inside the folder. The sidecar normally supplies baseModel for ComfyUI subfolder selection. Sidecar and model availability or validity are not guaranteed to match.

## Decision

For a LoRA named Ch_Anima_V1:
- Move the model from <ArchiveRoot>/Ch_Anima_V1.safetensors to <ComfyUiLoraPath>/<mapped folder>/Ch_Anima_V1.safetensors when the model and mapping are available.
- Move an existing sidecar from <ArchiveRoot>/Ch_Anima_V1/Ch_Anima_V1.safetensors.json to <GalleryPath>/Civitai Archive/Ch_Anima_V1/Ch_Anima_V1.safetensors.json regardless of model availability or sidecar JSON validity.
- Never copy the sidecar to ComfyUI.
- Move Civitai image assets (Thumbnail, Metadata, and optional Full), model, and sidecar. Stage and verify each destination before deleting its source. For image sets, commit the complete destination set before deleting any source member. If a destination has different content or cannot be committed, retain the corresponding source. If source deletion fails after commit, retain both copies and report a warning without rolling back the destination.

## Base Model resolution

1. Read a non-empty top-level baseModel string from a valid sidecar.
2. If unavailable, scan image Metadata JSON companions belonging to the same LoRA in deterministic ordinal path order and use the first non-empty model.baseModel string.
3. If no usable value exists, warn and skip only the model transfer. Preserve any existing sidecar.
4. If the Base Model key is not configured, prompt the user to select an existing mapped folder, the ComfyUI root, a new relative folder, or skip model import. Persist a selected mapping in settings.json.

## Conflict and safety policy

- Model and sidecar are independent assets with independent outcomes.
- If a destination exists with identical SHA-256 content, treat that asset as already transferred and remove the matching source.
- If a destination exists with different content, do not overwrite it; report the conflict for that asset. Do not discard the other independent asset.
- Validate new relative folder values and ensure the resolved model destination remains within ComfyUiLoraPath.
- Reject absolute paths and any '.' or '..' path segment.
- Process one model/sidecar set per LoRA folder, not once per image ImportItem.

## Consequences

Image ImportItem status remains independent of archive-level model/sidecar outcomes. Missing or invalid sidecar metadata may produce a warning while image Metadata supplies the model Base Model. Missing model does not block sidecar preservation. Unknown mapping requires an explicit user choice. Civitai sources are removed only after their corresponding destination assets are committed; failed or conflicting transfers retain their sources.

## Validation

See S6.13-T01, S6.13-T02, and S6.13-T03.
