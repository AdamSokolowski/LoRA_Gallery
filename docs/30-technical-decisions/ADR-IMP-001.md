# ADR-IMP-001 — Separate Local and Civitai Import Workflows

- Status: Accepted
- Date: 2026-12-29 (documented from prior owner decisions)
- Related requirements: REQ-IMP-001, REQ-LOC-001..006, REQ-CIV-001..009

## Context

Local import starts from ordinary images selected as files or directory contents. Civitai Archive import starts from an existing archive with related Full, Metadata, and Thumbnails directories and may also contain LoRA model files. They have different source discovery, companion rules, output conventions, and source-mutation rules.

Earlier implementation attempts allowed Local paths to flow through validation that expected a Civitai Images/Full directory. This violated the Local workflow contract.

## Decision

Keep source-specific discovery and preparation logic separate. Shared orchestration, persistence, staged commit, and rollback may be reused only where their contracts are genuinely identical.

- Local path: enumerate user image files; generate initial JSON and thumbnail; apply Move or Link behavior.
- Civitai path: discover Thumbnails as primary items; find required JSON and optional Full; copy archive assets; do not modify source files.

The selected source type must be persisted without reinterpretation.

## Consequences

- Avoid cross-source validation leakage.
- Changes to image-set conventions must be implemented in Civitai-specific helpers.
- Shared execution code must explicitly branch on source type and target behavior.
- Tests must include both source types for any shared orchestration change.

## Validation

See S6.3-T01, S6.9-T01, and S6.11-T01.
