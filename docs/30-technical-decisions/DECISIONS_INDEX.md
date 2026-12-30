# Technical Decision Index

ADRs explain why a technical choice was made. They do not replace requirements or test cases.

| ADR | Decision | Status |
|---|---|---|
| ADR-IMP-001 | Keep Local and Civitai source workflows separate | Accepted |
| ADR-IMP-002 | One Civitai ImportItem is a Thumbnail + JSON + optional Full set | Accepted |
| ADR-IMP-003 | Preserve the complete image filename in preferred Civitai JSON names | Accepted |
| ADR-IMP-004 | Civitai sources are immutable; Local supports Move or Link | Accepted |
| ADR-IMP-005 | Keep model sidecars in the Gallery archive; copy only safetensors to ComfyUI with safe pair semantics | Accepted |
| ADR-IMP-005 | Keep model sidecars in the Gallery archive; copy only safetensors to ComfyUI with safe pair semantics | Accepted |

A new ADR is required when a decision changes storage format, schema, transaction boundaries, compatibility, conflict policy, or public service/data contracts. Record superseded ADRs rather than deleting them.
