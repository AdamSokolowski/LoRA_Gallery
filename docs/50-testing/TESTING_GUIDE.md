# Testing Guide

## Test levels

- **Acceptance**: proves an approved requirement using a defined example.
- **Regression**: protects a previously implemented behavior from reappearing defects.
- **Exploratory**: identifies ambiguity and gathers evidence before requirements/decisions are finalized.

One scenario can serve as both Acceptance and Regression after the first successful result. Its expected result remains normative; its execution history is recorded separately.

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
