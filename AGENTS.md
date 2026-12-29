# Project Working Rules

These rules apply to every code, test, and documentation change.

## Context recovery

Before a task, read in this order:
1. AGENTS.md
2. docs/INDEX.md
3. docs/00-overview/PROJECT_STATE.md
4. docs/00-overview/BRANCH_POLICY.md
5. Requirement documents linked by the task
6. Relevant module documents and ADRs
7. The exact Stage document and its test scenarios
8. Current source files and their direct callers/dependencies

Do not load the entire documentation tree by default. Follow only the links relevant to the task. Re-check the active branch and its HEAD before relying on source descriptions.

## Branch selection and safety

- The active working branch is explicitly recorded in docs/00-overview/PROJECT_STATE.md.
- Never assume that main is the active implementation branch.
- Before every task, query the repository's current branch refs and verify that the recorded active branch exists. Read source files from that exact branch/ref.
- If the task is a new implementation Stage and no active feature branch is recorded, create a feature branch from the latest agreed base branch as described in docs/00-overview/BRANCH_POLICY.md.
- Do not implement Stage changes directly on main. Keep main as the stable integration branch.
- Do not silently switch branches. When moving work to another branch, update PROJECT_STATE.md on the new branch with its purpose, base branch, starting commit, current HEAD, and status.
- Commits for a task belong on its active working branch. Do not copy unmerged feature code or mark it as integrated on main.
- Before updating a branch ref, fetch its latest HEAD and use an expected-SHA/lease check. If the branch moved, stop and inspect the new commits; do not force-push over them.
- After an accepted merge, update PROJECT_STATE.md on main to identify main as the active branch (unless the owner has explicitly selected another ongoing task/branch).
- If the owner explicitly asks to work on main, confirm the instruction in the task context and still record the exception in PROJECT_STATE.md.

## Source-of-truth hierarchy

When sources disagree:
1. Explicit requirements and decisions confirmed by the project owner define intended behavior.
2. Current code on the agreed active branch defines what is implemented.
3. Owner-reported build/test results define what was actually verified.
4. Stage notes and historical patch descriptions provide history.
5. Older README files and prior chat summaries are secondary.

Requirements must not be rewritten merely to match a current bug. Keep intended behavior, actual code, and verification evidence separate.

## Required workflow

For each task:
1. Identify Stage ID, requirement IDs, ADRs, and relevant test IDs.
2. Verify active branch, base branch, and current HEAD.
3. Inspect the active branch's current source and affected callers. Do not treat an old ZIP or chat snippet as current source.
4. Trace data contracts, settings, schema, paths, and side effects.
5. Preserve confirmed working behavior unless explicitly changed.
6. Implement the smallest coherent change.
7. Review nullable handling, path safety, cleanup/rollback, error reporting, and regression risk.
8. Update affected requirements, ADRs, and module documentation when needed.
9. Add/update a separate test-scenario file for every new or changed scenario.
10. Update the Stage document and PROJECT_STATE.md on the active working branch.
11. Report exactly what changed and what still requires an owner-run build/test.

## Verification statuses

- Proposed: suggested, not approved.
- Approved: accepted by the owner.
- Implemented: code exists; build/test may be unknown.
- Build verified: owner reported a successful build for the identified source snapshot.
- Test passed / Test failed: owner reported the scenario result.
- Blocked: a dependency or decision prevents progress.
- Superseded: replaced by a later approved requirement/decision.

Never infer successful build/test from generated code, a ZIP, or a commit. Record the branch/commit when known. Distinguish static code review from an owner-run build or test.

## Project constraints

- Target: net10.0-windows, WPF.
- Keep package versions in docs/30-development/NUGET_DEPENDENCIES.md. SQLitePCLRaw.lib_e_sqlite3 must remain 3.53.3 unless the owner explicitly approves a change. Do not downgrade it to 2.1.11.
- Any C# file using Path, File, or Directory must include using System.IO;, unless a global using or fully qualified name already applies.
- Normalize filesystem paths and prevent destination traversal outside Gallery_Path.
- Local and Civitai are separate source contracts.
- Civitai Archive source files are immutable. Local Move may remove a source only after the destination set is committed.
- Never overwrite silently. Apply explicit conflict decisions and preserve recoverable backups on failure.
- Metadata JSON is authoritative; SQLite is the index unless an approved decision changes this.
- Preserve user files and existing project behavior. Avoid unrelated refactoring or schema changes.

## Import invariants

- One Civitai image ImportItem represents required Thumbnail + required JSON + optional Full.
- Preferred Civitai JSON filename preserves the complete image filename: image_001.jpeg.json. The legacy image_001.json may be accepted as a source compatibility format.
- Civitai Full is optional. When it is absent, the gallery must use Thumbnail as the full-size fallback.
- Local import starts from a normal image file and must not require an Images/Full source folder.
- Local generated metadata uses <base-name>.json; its generated thumbnail uses <base-name>.jpg.
- Persist the correct SourceType for each workflow.

## Documentation rules

Keep documents focused and link rather than duplicate. Give every requirement, ADR, Stage, and test a stable ID. A test records input, setup, operation, expected output, assertions, and verification status. Record actual outcomes only when supplied by the owner or directly verified. Update PROJECT_STATE.md after meaningful milestones. Do not delete history; mark it superseded when needed. Documentation language is English.
