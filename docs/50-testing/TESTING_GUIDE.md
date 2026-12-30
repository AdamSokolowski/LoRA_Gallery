# Testing Guide

## Test levels

- **Acceptance**: proves an approved requirement using a defined example.
- **Regression**: protects a previously implemented behavior from reappearing defects.
- **Exploratory**: identifies ambiguity and gathers evidence before requirements/decisions are finalized.

One scenario can serve as both Acceptance and Regression after the first successful result. Its expected result remains normative; its execution history is recorded separately.

## Fixture authoring conventions for Windows Civitai Archive tests

Use the following values as defaults when generating deterministic Civitai Archive test fixtures, unless a scenario has a reason to vary them:

- Source archive root: `X:\CivitAI_Archive_Source_Folder\`
- `GalleryPath = Y:\Gallery_DB_Target_Folder`
- `ComfyUiLoraPath = Y:\ComfyUI\models\loras\imported`
- Example LoRA folder: `Ch_Anima_V1`
- Default image filename: `image_001.jpeg`; use `image_002.jpeg` for a second image in the same fixture.
- Example sidecar property: `"baseModel": "Anima"`
- Example `LoraSubfolders` mapping: `Anima -> anima`

These values are **authoring conventions**, not a mandatory checklist to repeat in every test scenario. When documenting a concrete test, let the complete paths communicate the source root, LoRA folder, image basename, and extension. Do not add separate bullets that restate those same values.

For example, list the actual files directly:

~~~text
X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1.safetensors
X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Ch_Anima_V1.safetensors.json
X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Images\Thumbnails\image_001.jpeg
X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Images\Metadata\image_001.jpeg.json
X:\CivitAI_Archive_Source_Folder\Ch_Anima_V1\Images\Full\image_001.jpeg
~~~

Then include the relevant file content and only the independent settings needed to reproduce the test, for example:

~~~json
{
  "baseModel": "Anima"
}
~~~

~~~text
GalleryPath = Y:\Gallery_DB_Target_Folder
ComfyUiLoraPath = Y:\ComfyUI\models\loras\imported
LoraSubfolders: Anima -> anima
~~~

The paths above are deterministic documentation fixtures, not assumptions about the owner's actual drive layout. Include `Images\Full` only when a scenario tests Full-file handling or needs to represent a Full file that is present. Civitai Full is optional. State explicitly when an optional Full file is intentionally absent and that absence affects the expected result.

Use the smallest fixture that proves the behavior. Two image sets are sufficient to verify that one model/sidecar pair is transferred once across multiple image ImportItems. A larger count is unnecessary unless the scenario is a load/performance test or exercises a count-dependent defect. For independent error cases, use one minimal image set per case and vary only the condition under test.

## Before running a scenario

1. Read the referenced requirements and ADRs.
2. Use a disposable source archive, Gallery_Path, database, and ComfyUI model directory.
3. Record branch and commit SHA.
4. Build the application and record the result.
5. Capture source and destination directory trees before the run.
6. Ensure tests that involve Move, Replace, or rollback cannot touch user data.

## While running

- Follow the operation steps exactly.
- Do not adjust expected output to match an incorrect result.
- Capture UI messages, ImportJob/ImportItem IDs, error details, and relevant SQLite rows.
- For file integrity, compare SHA-256 hashes when appropriate.
- For image outputs, verify actual decodability and dimensions, not only file existence.

## After running

Record:
- execution date/time and tester;
- branch and commit;
- build result;
- actual result and observed differences;
- pass/fail/blocked status;
- evidence (logs, SQL queries, screenshots, hashes, folder tree).

A test is **Test passed** only when the observed result matches all required assertions. A successful build alone is not a passing functional test.

## Database inspection

Useful read-only queries:

~~~sql
SELECT * FROM ImportJobs ORDER BY StartedAtUtc DESC LIMIT 20;

SELECT *
FROM ImportItems
WHERE JobId = '<job-id>'
ORDER BY CreatedAtUtc, Id;

PRAGMA foreign_key_check;
PRAGMA user_version;
~~~

Use the exact Job ID shown by the application. Do not edit rows manually as part of normal acceptance testing; use a disposable database when testing corruption or rollback recovery.

## Test data safety

Never point test import Move/Replace operations at the production archive or production ComfyUI folder. Create small deterministic fixtures, with different content for same-name images so preview and file-association mistakes are visible.
