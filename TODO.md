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
**Last updated:** 2026-12-04

Phases follow [PLAN.md](./PLAN.md) §5. Each phase is one branch `ai/feature/gateway-project-<phase>` from `feature/gateway-project` and one PR into it. Pre-flight for each phase: `dotnet build` and `dotnet test` pass on the new branch before any edit.

## 🔄 In Progress

- [ ] [1.8] Smoke login against a test homeserver (dashboard, user, room, media preview) – needs the owner's test homeserver; container start and login page checked (1.5)

## ⏭️ Next Up

### Phase 2: Gateway test project (mechanical) – `ai/feature/gateway-project-phase-2`

- [ ] [2.5] Own commit, may come first: `MediaRangeForwardingTests` gets its gateway through `MatrixAuthGateway` with the app's policy; fake homeserver answers discovery and probes; 27 tests green; mutation of `Range` forwarding still fails them
- [ ] [2.1] `tests/SynapseAdmin.TestSupport` with `RecordingLogger` (`R100`), referenced from `SynapseAdmin.Tests`
- [ ] [2.2] Create `tests/SynapseAdmin.Gateways.Tests`, add to `.slnx` under `/tests/`
- [ ] [2.3] `git mv` the five pure gateway test files (`R100`)
- [ ] [2.4] Split `HomeserverDestinationPolicyTests`, `UserMediaPaginationTests`, `SecurityInfrastructureTests` without changing a test body; search `tests/` for moved names in quotes first; fully qualified test list before = after
- [ ] [2.6] Remove `InternalsVisibleTo SynapseAdmin.Tests` from the gateway csproj
- [ ] [2.7] Dependabot: `/tests/SynapseAdmin.Gateways.Tests`, `/tests/SynapseAdmin.TestSupport`
- [ ] [2.8] Full test run, also `LANG=de_DE.UTF-8`: total count unchanged, all green
- [ ] [2.9] Docs: AGENTS.md (structure, commands, `RecordingLogger` location, which project holds gateway tests)

### Phase 3: Enforce boundaries (structural) – `ai/feature/gateway-project-phase-3`

- [ ] [3.1] Boundary tests (a), (b), (c), (d), (d2), (h) in `GatewayAssemblyBoundaryTests`, (e), (f) in `AppBoundaryTests`; (c), (d), (h) fail for the right reason; mutation check for each
- [ ] [3.1b] `DestinationPolicyHookTests`: entry, hop and address checks with a recording policy; refusal stops the flow; mutation check
- [ ] [3.2] `SynapseAdminGateway`, `MatrixGatewayBase`, `JsonStringConverter` → `internal`; (c), (h) pass
- [ ] [3.3] `IHomeserverDestinationPolicy` keeps three members, doc comment rewritten; (d) passes
- [ ] [3.4] Docs: AGENTS.md (Interfaces & DI, Gateway Pattern, Contract, SSRF, Known Pitfalls DTO name overlap); ARCHITECTURE.md §3 layering

### Phase 4: Registration, `LibMatrix` out of the app (structural) – `ai/feature/gateway-project-phase-4`

- [ ] [4.1] Test first: `AddMatrixGateways` in a bare `ServiceCollection` (lifetimes, policy instance, null policy throws); fails
- [ ] [4.2] Add `GatewayServiceCollectionExtensions.AddMatrixGateways`; 4.1 passes
- [ ] [4.3] `Program.cs`: `AddMatrixGateways(homeserverPolicy)`, remove `AddRoryLibMatrixServices` and its using; `WebApplicationFactory` tests green; smoke login (Synapse, Tuwunel if available)
- [ ] [4.4] Boundary test (g): app and app test assemblies reference no `LibMatrix`, `LibMatrix.EventTypes`, `ArcaneLibs`; mutation check
- [ ] [4.5] `PrivateAssets="compile"` or `DisableTransitiveProjectReferences`; `using LibMatrix;` in a service no longer compiles; publish output and Docker image still contain the three DLLs; container starts, login works
- [ ] [4.6] Docs: AGENTS.md (Gateway Pattern, Dynamically Wired Code if needed); ARCHITECTURE.md ADR 0001

### Final

- [ ] [F.1] Remove `feature/gateway-project` from the CI triggers; reset `PLAN.md` and `TODO.md` to their templates (move open Backlog items to issues first)
- [ ] [F.2] PR `feature/gateway-project` → `main`, merge commit (no squash); CI and Docker image green; delete the integration branch

## ⛔ Blocked

- [ ] <!-- Task – blocked by: <reason> – needs: <what/who> -->

## 📋 Backlog

Deferred by [PLAN.md](./PLAN.md) §9, not part of this work; decide at F.1 whether they become issues:

- [ ] Wrap every `LibMatrix` exception in exceptions of the gateway's own (changes what the logs show)
- [ ] Give the gateway DTOs names of their own (ends 16 name overlaps with `LibMatrix`), together with namespace rename B′ if it ever happens

## 🐛 Bugs / Follow-ups Found During Work

- [ ] 

## ✅ Done

- [x] 2026-12-01 – [0.1] Plan drafted and refined – PR #635 (49598be, 68493f9, 6012c94)
- [x] 2026-12-04 – [0.1] Plan approved, PR #635 merged (64d4f4d)
- [x] 2026-12-04 – [1.0] CI triggers and AGENTS.md "Integration Branches" rule
- [x] 2026-12-04 – [1.1] gateway csproj, packages pinned at 10.0.15 (shared framework here); `.slnx` updated
- [x] 2026-12-04 – [1.2] 78 files, all `R100`
- [x] 2026-12-04 – [1.3] app references only the gateway project; `SynapseAdmin.Tests` references it directly
- [x] 2026-12-04 – [1.4] nothing needed: builds without further `<Using>` items
- [x] 2026-12-04 – [1.5] image built; contains `SynapseAdmin.Gateways.dll`, `LibMatrix*.dll`, `ArcaneLibs.dll`; container starts, `/login` 200, policy startup line logged
- [x] 2026-12-04 – [1.6] `/src/SynapseAdmin.Gateways` added
- [x] 2026-12-04 – [1.7] 2,509 passed (EN and DE), test list identical; same 151 build warnings (all in LibMatrix/ArcaneLibs); app resolves none of the three packages (pruned in favour of the shared framework)
- [x] 2026-12-04 – [1.9] AGENTS.md (tech stack, tree, N-Tier, Gateway Pattern); ARCHITECTURE.md §3 diagram, table, layering rule, ADR 0007

## Definition of Done (applies to every task)

- [ ] Code implemented according to [PLAN.md](./PLAN.md) and [AGENTS.md](./AGENTS.md) conventions
- [ ] Unit, bUnit, and/or integration tests added/updated and passing (`dotnet test`)
- [ ] Solution builds cleanly with no warnings/errors introduced (`dotnet build`)
- [ ] [SPEC.md](./SPEC.md) `[Planned]` tags finalized (and [ARCHITECTURE.md](./ARCHITECTURE.md) / localization updated if applicable)
- [ ] No secrets, tokens, or real user PII committed
