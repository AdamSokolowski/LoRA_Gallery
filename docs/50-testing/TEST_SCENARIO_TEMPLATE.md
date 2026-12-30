# Sx.y-Tnn — Scenario title

- **Type:** Acceptance / Regression / Exploratory
- **Specification status:** Draft / Approved
- **Execution status:** Not run / Passed / Failed / Blocked
- **Related requirements:** REQ-...
- **Related ADRs:** ADR-...

## Purpose

What behavior is being specified or verified?

## Test environment

OS, app version/commit, database version, disposable paths.

## Input Data

Describe the fixture, relevant relationships between files, and why those inputs exercise the scenario. Keep explanatory text separate from the concrete example values below.

## Example Input Data Values

List complete, fully qualified paths for the actual source files, exact relevant JSON contents, and initial destination files or hashes when applicable. Include only settings that are needed to reproduce the scenario and cannot be inferred from the paths, such as `GalleryPath`, `ComfyUiLoraPath`, or a relevant `LoraSubfolders` mapping. Mark optional or intentionally absent files explicitly.

Use the shared [Civitai Archive fixture authoring conventions](TESTING_GUIDE.md#fixture-authoring-conventions-for-windows-civitai-archive-tests) as defaults when generating examples. They are not a checklist to copy into every scenario: do not separately repeat the source root, LoRA folder name, image basename, or extension when those are already evident from the complete paths. The path list is the authoritative statement of which files exist.

## Setup

List preconditions and preparation steps, including initial destination contents and initial database rows. Identify which files or destinations must be absent, present, identical, or different before the run.

## Operation

Exact UI steps or service operation.

## Expected Output

Describe the required behavior and outcome without repeating every path. Make clear which outputs must exist, which must not exist, and whether partial success is allowed.

## Expected Output Values

List the exact destination paths and filenames, relevant file contents, expected database values/statuses, and expected user-visible result. Explicitly list full paths for files that must not be created or overwritten. Do not add separate values for path components already evident from the complete paths.

## Assertions

A finite checklist of conditions that must all be true. Use hashes where file identity matters.

## Actual result

Date, tester, branch/commit, build result, observed behavior, evidence links, and pass/fail/blocked status.

Never overwrite expected output with actual output. If the requirement changes, update the requirement/ADR and revise the scenario intentionally.
