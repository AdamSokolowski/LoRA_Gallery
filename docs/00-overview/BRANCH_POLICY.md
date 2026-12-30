# Branch Policy

## Purpose

This policy defines the repository's production, development, and task branches. It is mandatory for every code and documentation task. The active task branch is recorded in [Project State](PROJECT_STATE.md); always verify the actual GitHub refs and HEAD before working.

## Branch roles

- `main` is the **production branch**. It contains only the version accepted for production.
- `dev` is the **development integration branch**. All completed feature and fix branches are merged into `dev`.
- `feature/*` branches contain feature or Stage implementation work and are created from the latest `dev`.
- `fix/*` branches contain focused bug fixes and are created from the latest `dev`, unless the fix is tightly coupled to an active feature and the owner explicitly chooses that feature branch.
- Optional `docs/*` branches contain standalone documentation work and target `dev` like feature branches.

## Mandatory merge flow

```text
feature/* ──┐
fix/* ──────┼──> dev ───> main
docs/* ─────┘
```

Rules:

1. Feature, fix, and docs branches target **dev**, never main.
2. The only permitted source branch for a merge into **main** is **dev**.
3. Never create a Pull Request from a feature, fix, or docs branch directly to main.
4. Production promotion is performed by a Pull Request from `dev` to `main`, after the owner accepts the integrated changes and the required build/tests pass.
5. Do not merge a feature branch into main, even if it appears independently ready.
6. Do not push implementation work directly to main. Main is updated only through the dev-to-main integration path.
7. Do not bypass this flow with cherry-picks or direct ref updates that effectively place feature/fix commits on main outside the dev integration path.
8. If GitHub branch protection/rulesets are available, configure them to require PRs and restrict main's allowed merge source/process accordingly. Documentation alone does not enforce GitHub permissions.

## Naming

Use lowercase, slash-separated names:

- `feature/stage-6.12-civitai-metadata`
- `feature/stage-6.13-safetensors-transfer`
- `fix/import-thumbnail-staging`
- `docs/branch-policy`

## Starting a task

1. Read `AGENTS.md`, `docs/INDEX.md`, `PROJECT_STATE.md`, and this policy.
2. Query GitHub for current refs and HEADs of `main` and `dev`.
3. For a new feature/fix/docs task, create its branch from the latest `dev`, not main.
4. Check for an existing task branch before creating a duplicate. Reuse it only when it is clearly the active branch for the same task.
5. Record the task branch, base branch and starting SHA, current HEAD, task ID, and status in `PROJECT_STATE.md` on the task branch.
6. Make all task commits on that task branch.

## Resuming or switching work

Before resuming, query the current branch refs and inspect the active task branch's latest HEAD. Read source and documentation from that exact ref. Never infer the active branch from an old conversation or from a planned branch name.

If the owner changes the active task, update Project State on the newly selected branch. Record paused work, its last commit, and next action before switching away when practical.

## Completing and integrating a task

1. Update affected requirements, ADRs, module documentation, Stage notes, and test scenarios on the task branch.
2. Report the exact branch and commit for the owner's build and tests.
3. After the owner accepts the changes, create a PR from the task branch into `dev`.
4. Merge the PR into `dev` only after review and required checks.
5. Verify the integrated state on `dev`; resolve integration regressions there.
6. Production promotion is a separate PR from `dev` into `main`. Do this only when the owner authorizes a production release and the integrated build/tests are accepted.
7. After production merge, record the merge commit and release verification in Project State on main.
8. Keep or delete task branches according to the owner's preference; never delete without approval.

## Current branch state

- main: production.
- dev: development integration; Stage 6.12 was integrated by PR #1 with squash merge commit 35f7f9b8690f8ff09a6bf9deebbedd1d5d54279a.
- Active task branch: `feature/stage-6.13-safetensors-transfer`, based on `dev` at `6d8e0acc77c204a88e9dcd043354e1b71395bca0`; Stage 6.13 implementation and documentation are in progress. Stage 6.12 is complete and integrated.
- The Stage 6.12 task branch feature/stage-6.12-civitai-metadata is retained; no deletion was requested.
- See [Project State](PROJECT_STATE.md) for the current dev HEAD, verification evidence, open work, and next action.
