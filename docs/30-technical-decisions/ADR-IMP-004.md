# ADR-IMP-004 — Source Immutability and Local Move/Link Semantics

- Status: Accepted
- Date: 2026-12-29 (documented from prior owner decisions)
- Related requirements: REQ-LOC-002, REQ-LOC-003, REQ-CIV-007

## Context

The Civitai archive is a persistent source collection and must not be changed by gallery imports. Local users, by contrast, explicitly choose whether an image is moved into the gallery or retained in its original path with a shortcut reference.

## Decision

- Civitai Archive: always copy. Never move, rename, delete, or rewrite source archive files.
- Local Move: stage and commit the destination set first; only then remove the source image.
- Local Link: retain the source and create a Windows shortcut in the destination Full folder. The shortcut points to the original file path.

## Consequences

Execution must not infer Move/Link from a shared default. The behavior must be tied to the persisted source type and TargetBehavior. Rollback must not delete Local source data before destination commit.

## Validation

See S6.4-T01 and S6.11-T01.
