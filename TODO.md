# TODO

<!--
HOW TO USE THIS FILE (instructions for the AI agent):
- This is the SINGLE-TASK execution checklist derived from the approved PLAN.md (ignore if PLAN.md is blank template or Done).
- Work on ONE task at a time, top to bottom within "Next Up", unless the user says otherwise.
- Before starting a task: move it to "In Progress".
- After finishing a task: verify it (`dotnet build` & `dotnet test`), tick the checkbox, move it to "Done"
  with the date and a short note (e.g. commit hash or files changed).
- If you discover new work, add it to "Backlog" or "Bugs / Follow-ups" – do not silently expand the current task.
- If a task is blocked, move it to "Blocked" with the reason and what is needed.
- Keep entries short. Reference PLAN step IDs (e.g. [1.2]) and spec IDs (e.g. FR-15, AC-10).
- ON COMPLETION (before merging the PR, or before starting the next task): finalize `[Planned]` items in SPEC.md and clear/reset this file (and PLAN.md) back to the blank template from `main` (optionally preserving any real unresolved follow-ups in Backlog, or moving them to GitHub Issues).
-->

**Related:** [SPEC.md](./docs/SPEC.md) · [PLAN.md](./PLAN.md) · [ARCHITECTURE.md](./docs/ARCHITECTURE.md)

## 🔄 In Progress

- [ ] [3.3] After the first publication: link the demo in README.md and DOCKERHUB.md, remove the last `[Planned]` in SPEC.md §8, reset PLAN.md and TODO.md

## ⏭️ Next Up

## ⛔ Blocked

- [ ] <!-- Task – blocked by: <reason> – needs: <what/who> -->

## 📋 Backlog

- [ ] 

## 🐛 Bugs / Follow-ups Found During Work

- [ ] 

## ✅ Done

- [x] 2027-01-01 – [1.1]–[1.3] Demo project, signed-in host and sample data
- [x] 2027-01-01 – [2.1]–[2.4] Site generator, site check and menu (188 pages, 0 problems)
- [x] 2027-01-01 – [3.1]–[3.2] Workflow `demo-pages.yml` and Dependabot entries (the workflow can only run after the merge)
- [x] 2027-01-01 – [3.3] AGENTS.md, ARCHITECTURE.md, TESTING.md, SPEC.md

## Definition of Done (applies to every task)

- [ ] Code implemented according to [PLAN.md](./PLAN.md) and [AGENTS.md](./AGENTS.md) conventions
- [ ] Unit, bUnit, and/or integration tests added/updated and passing (`dotnet test`)
- [ ] Solution builds cleanly with no warnings/errors introduced (`dotnet build`)
- [ ] [SPEC.md](./docs/SPEC.md) `[Planned]` tags finalized (and [ARCHITECTURE.md](./docs/ARCHITECTURE.md) / localization updated if applicable)
- [ ] No secrets, tokens, or real user PII committed
