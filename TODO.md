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

**Related:** [SPEC.md](./SPEC.md) · [PLAN.md](./PLAN.md) · [ARCHITECTURE.md](./ARCHITECTURE.md)
**Last updated:** 2026-11-30

## 🔄 In Progress

- [ ] [2.1] bUnit `RoomGalleryMetadataRetryTests` (five scenarios, PLAN §6)

## ⏭️ Next Up

- [ ] [2.2] Gallery: `_failedMetadataMxcs`, `FilterMatch.LookupFailed`, clear per pass
- [ ] [2.3] Gallery: failure note, Retry button, `GalleryLookupFailed` / `Retry` strings (EN, DE, FR)
- [ ] [3.1] Finalize `[Planned]` SPEC text; AGENTS.md Known Pitfall "Room Gallery Filters Need Metadata"
- [ ] [3.2] Reset PLAN.md / TODO.md; build, test (also `de_DE`); PR `Resolves #623`

## ⛔ Blocked

## 📋 Backlog

## 🐛 Bugs / Follow-ups Found During Work

## ✅ Done

- [x] 2026-11-30 – [1.3] `CopyMetadataFrom_ReplacesOnlyTheMetadataFields` checks the flag stays (mutation: copying it fails both cases)
- [x] 2026-11-30 – [1.2] `MetadataLookupFailed` set for thrown and timed-out lookups, not for `null` or a refusal; `RoomServiceCharacterizationTests`, `RoomMediaDeduplicationTests`
- [x] 2026-11-30 – [1.1] Gateway returns `null` for `M_NOT_FOUND`; wire-level tests for `M_NOT_FOUND`, `M_UNRECOGNIZED`, bare 404, 503
- [x] 2026-11-30 – [0.1] SPEC.md §10, AC-10 and decision log extended (`[Planned]`)

## Definition of Done (applies to every task)

- [ ] Code implemented according to [PLAN.md](./PLAN.md) and [AGENTS.md](./AGENTS.md) conventions
- [ ] Unit, bUnit, and/or integration tests added/updated and passing (`dotnet test`)
- [ ] Solution builds cleanly with no warnings/errors introduced (`dotnet build`)
- [ ] [SPEC.md](./SPEC.md) `[Planned]` tags finalized (and [ARCHITECTURE.md](./ARCHITECTURE.md) / localization updated if applicable)
- [ ] No secrets, tokens, or real user PII committed
