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

- Branch roles are fixed: `main` is production, `dev` is development integration, and `feature/*`, `fix/*`, and `docs/*` are task branches.
- Every feature/fix/docs PR targets `dev`; never target `main` from a task branch.
- Only `dev` may be the source of a PR/merge into `main`. Production promotion requires an owner-authorized PR from `dev` to `main`.
- Do not push task implementation directly to main, and do not bypass the merge path using cherry-picks or direct ref updates.
- Before every task, query current GitHub refs and verify the active branch recorded in docs/00-overview/PROJECT_STATE.md. Read source files from that exact branch/ref.
- Create new feature/fix/docs branches from the latest `dev`, not main. Check whether a suitable task branch already exists before creating one.
- Do not silently switch branches. Update PROJECT_STATE.md on the selected task branch with its purpose, base branch, starting commit, current HEAD, and status.
- Before updating a branch ref, fetch its latest HEAD and use an expected-SHA/lease check. If the branch moved, stop and inspect the new commits; do not force-push over them.
- After a task PR is merged, update Project State on dev. After a dev-to-main production PR is merged, update Project State on main.
- See docs/00-overview/BRANCH_POLICY.md for the full mandatory workflow.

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
- Civitai Archive imports use Move semantics: source assets are removed only after their corresponding destination is committed and verified. Local Move remains a separate source workflow.
- Civitai Archive import is copy-only throughout development and acceptance testing: copy image assets, model files, and sidecars; never delete, rename, rewrite, or move source files. Any future Civitai move mode requires a separate approved requirement and decision.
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

Keep documents focused and link rather than duplicate. Give every requirement, ADR, Stage, and test a stable ID while it is active. A test records input, setup, operation, expected output, assertions, and verification status. Record actual outcomes only when supplied by the owner or directly verified. Update PROJECT_STATE.md after meaningful milestones. Documentation language is English.

## Test scenario authoring

- Separate descriptive `Input Data` from concrete `Example Input Data Values`.
- In `Example Input Data Values`, list complete, fully qualified paths for the actual source files. Include exact filenames and extensions, relevant JSON contents, and only the settings needed to reproduce the scenario that are not inferable from the paths (for example `GalleryPath`, `ComfyUiLoraPath`, and the `LoraSubfolders` mapping).
- Do not repeat source-root names, LoRA folder names, image base names, or extensions as separate bullets when those values are already explicit in the listed full paths.
- Treat shared path/name conventions in `TESTING_GUIDE.md` as authoring defaults for generating deterministic examples, not as boilerplate that must be copied into every test.
- In `Expected Output Values`, list exact destination paths and explicitly identify required absent outputs or files that must remain unchanged. Avoid repeating path components as separate values.
- Use the smallest fixture that proves the behavior. Add multiple image sets only when the scenario needs to verify behavior across multiple ImportItems or another count-dependent condition.

## Test scenario lifecycle

- Keep active test IDs sequential within a Stage.
- Before a scenario has been executed and has no owner-reported result or other history that must be retained, remove it when its coverage is redundant and renumber subsequent active scenarios to keep the sequence continuous. Update every affected reference in the Stage document, test catalog, and Project State.
- Preserve a scenario's ID and execution record once actual test history or owner-reported evidence is attached, or when an external reference makes the ID part of the project history. In that case, use `Superseded` only when retaining the record is useful; do not keep an unexecuted redundant test solely to preserve its number.
