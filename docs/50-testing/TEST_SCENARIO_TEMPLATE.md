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

Provide exact sample paths, filenames/extensions, JSON content or relevant properties, settings values, initial destination contents, and hashes where applicable. Use the shared [Windows import test-path conventions](TESTING_GUIDE.md#standard-example-paths-for-windows-civitai-archive-tests) unless the scenario requires another layout. Mark optional or intentionally absent files explicitly.

## Setup

List preconditions and preparation steps, including initial destination contents and initial database rows. Identify which files or destinations must be absent, present, identical, or different before the run.

## Operation

Exact UI steps or service operation.

## Expected Output

Describe the required behavior and outcome without repeating every path. Make clear which outputs must exist, which must not exist, and whether partial success is allowed.

## Expected Output Values

List the exact destination paths, filenames, relevant file contents, expected database values/statuses, and expected user-visible result. For negative cases, explicitly list files that must not be created or overwritten.

## Assertions

A finite checklist of conditions that must all be true. Use hashes where file identity matters.

## Actual result

Date, tester, branch/commit, build result, observed behavior, evidence links, and pass/fail/blocked status.

Never overwrite expected output with actual output. If the requirement changes, update the requirement/ADR and revise the scenario intentionally.
