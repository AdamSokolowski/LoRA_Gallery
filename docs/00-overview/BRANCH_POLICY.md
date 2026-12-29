# Branch Policy

## Purpose

This policy makes the source branch explicit so work can resume safely after a context reset. The selected branch is recorded in [Project State](PROJECT_STATE.md); the project instructions require checking that record and the repository refs before every task.

## Branch roles

- `main` is the stable integration branch. Do not place in-progress Stage implementation directly on main.
- A feature branch is the active working branch for one coherent Stage or feature.
- A short-lived fix may remain on its owning feature branch until that Stage is ready for review; do not create a new branch for every tiny correction unless the owner asks for it.

## Naming

Use lowercase, slash-separated names:

- `feature/stage-6.12-civitai-metadata`
- `feature/stage-6.13-safetensors-transfer`
- `fix/<area>-<short-description>`
- `docs/<short-description>`

## Starting a Stage

1. Read AGENTS.md, docs/INDEX.md, and PROJECT_STATE.md from main.
2. Fetch the latest main ref and record its SHA as the feature branch base.
3. Check whether a branch for that Stage already exists. Reuse it if it is the active branch and still belongs to the task; do not create duplicate branches casually.
4. If it does not exist, create it from the latest approved base branch.
5. Read PROJECT_STATE.md from the new branch and update:
   - stable/integration branch;
   - active working branch;
   - branch purpose;
   - base branch and starting commit;
   - current branch HEAD;
   - Stage/task ID;
   - branch status (Active, Ready for review, Merged, Abandoned).
6. Commit code and documentation changes to that branch.
7. Keep the Project State update on the same feature branch so its working context travels with the code.

## Switching or resuming a task

Before resuming:
1. Query the repository's current branches/refs.
2. Read the branch selection table in Project State.
3. Confirm that the recorded active branch exists.
4. Fetch its latest HEAD and inspect changes made since the recorded commit.
5. Read code and docs from that branch, not from main or an old local ZIP.

If the owner changes the active task, update Project State to the new active branch. If the task is paused, record it as paused and identify its last commit and next action.

## Finishing and merging

1. Complete code review and update affected requirements, ADRs, module docs, Stage docs, and test scenarios.
2. Report the exact branch and commit for the owner's build and tests.
3. After the owner accepts the build/tests, prepare a Pull Request or merge as explicitly instructed.
4. Do not update main by force. Use a compare-and-swap/expected-SHA update; if main has advanced, inspect and reconcile first.
5. After merge, update Project State on main: active branch becomes main (unless another task is already active), record the merge commit, and mark the feature branch as Merged.
6. The feature branch can be retained for history or deleted only with the owner's approval.

## Current selection

As recorded on 2026-12-30 in Project State:
- Active branch: `main`.
- Next planned feature branch: `feature/stage-6.12-civitai-metadata`.
- The planned feature branch has not yet been created.
