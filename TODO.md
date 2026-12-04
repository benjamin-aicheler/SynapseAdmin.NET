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

- [ ] [4.3] / [4.5] Smoke login against the owner's test homeserver (Synapse; Tuwunel if available), also covers [1.8]: dashboard, user, room, media preview; once in the Docker container (the first login loads `LibMatrix`)

## ⏭️ Next Up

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

- [ ] Flaky bUnit test on `main` (since #588, not part of this work): `RoomDetailsSpaceChildrenTests.LoadMore_IsHiddenWithoutANewToken` failed once in the German full run (no second page request recorded after "Load more"); tracked in #638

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
- [x] 2026-12-04 – [1.8] skipped: no test homeserver at hand; PR #636 merged without it; covered by the smoke run in [4.3]
- [x] 2026-12-04 – [2.5] `MediaRangeForwardingTests` gets its gateway from `MatrixAuthGateway` with the app's policy; fake homeserver also answers `/versions` and `whoami`; 12 tests green (PLAN said 27: miscount); removing `Range` forwarding fails 6
- [x] 2026-12-04 – [2.1] `tests/SynapseAdmin.TestSupport` with `RecordingLogger` (`R100`, still `internal`, `InternalsVisibleTo` both test projects)
- [x] 2026-12-04 – [2.2] `tests/SynapseAdmin.Gateways.Tests` in `.slnx` under `/tests/`
- [x] 2026-12-04 – [2.3] five pure gateway test files moved (`R100`)
- [x] 2026-12-04 – [2.4] split into `HomeserverDiscoveryClientTests` (with a test policy `ListedUrlsPolicy`), `SynapseAdminGatewayUrlTests`, `MatrixAuthGatewayCacheTests` (with `StubMatrixGateway`); `LoopbackServer` moved to TestSupport (both projects need it); bodies byte-identical; 2,502 list entries before and after, only the class of the 7 split tests changed
- [x] 2026-12-04 – [2.6] `InternalsVisibleTo SynapseAdmin.Tests` removed; app tests build against the public API
- [x] 2026-12-04 – [2.7] Dependabot: `/tests/SynapseAdmin.Gateways.Tests`, `/tests/SynapseAdmin.TestSupport`
- [x] 2026-12-04 – [2.8] 540 + 1,969 = 2,509 passed (EN); DE: one flake in `RoomDetailsSpaceChildrenTests` (#638), 5/5 green on rerun; same 151 warnings
- [x] 2026-12-04 – [2.9] AGENTS.md (tree, commands, Test Doubles, test hooks); ARCHITECTURE.md §3 test rows
- [x] 2026-12-04 – Phase 2 merged (#637); flaky test tracked in #638
- [x] 2026-12-04 – [3.1] `GatewayAssemblyBoundaryTests` (a, b, c, d, d2, h) and `AppBoundaryTests` (e, f); against the old code (c) failed for exactly the three public types, (d) for `Describe`/`HasAllowlist`, (h) for exactly the three leaks (both constructors, `MatrixGatewayBase.Homeserver`); each committed with the change that makes it pass, so every commit is green
- [x] 2026-12-04 – [3.1b] `DestinationPolicyHookTests`: the full order of 13 checks for discovery + login; refusal at entry, delegated client URL, redirect target, target address stops before the target is contacted; a refused login URL sends no credentials
- [x] 2026-12-04 – [3.2] the three types `internal`; (c), (h) pass
- [x] 2026-12-04 – [3.3] interface has three members, doc comment says when the gateway calls each; the app's rules moved to `HomeserverDestinationPolicy`'s doc comment; the test policies dropped the two members; (d) passes
- [x] 2026-12-04 – [3.1/3.1b] mutation checks: 9 of 9 caught, each by exactly its own test (ASP.NET Core use, policy class, public `ResponseOwningStream`, extra interface member, `InternalsVisibleTo` the app tests, public `LibMatrix`-typed DTO property, app type in a gateway namespace, `ServerBrand` in a service, skipped hop check)
- [x] 2026-12-04 – [3.4] AGENTS.md (Gateway Pattern, Contract, SSRF, Known Pitfalls: 13 DTO names shared with LibMatrix, not 16); ARCHITECTURE.md §3 layering
- [x] 2026-12-04 – Phase 3 verification: 557 gateway + 1,971 app tests green (EN and DE); same 151 warnings
- [x] 2026-12-04 – Phase 3 merged (#639)
- [x] 2026-12-04 – [4.1] `GatewayServiceCollectionExtensionsTests` (4 tests: descriptors and lifetimes, resolving in a bare provider with scope validation, the app's own memory cache kept, null policy throws); failed to compile before 4.2
- [x] 2026-12-04 – [4.2] `AddMatrixGateways`; mutation checks 4 of 4 caught (scoped→singleton, no null check, no memory cache, transient discovery client)
- [x] 2026-12-04 – [4.3] `Program.cs` uses `AddMatrixGateways(homeserverPolicy)`; `AddRoryLibMatrixServices` and the `LibMatrix.Services` and `Interfaces.Gateways` usings removed; app tests incl. `WebApplicationFactory` green (smoke login still open)
- [x] 2026-12-04 – [4.4] `AppBoundaryTests.App_AndItsTests_ReferenceNoMatrixSdkAssembly`; mutation checks: a `LibMatrix` type in a service and an `ArcaneLibs` type in an app test each make it fail
- [x] 2026-12-04 – [4.5] `PrivateAssets="compile"` on the gateway's two `LibMatrix` references; gateway tests reference `LibMatrix` themselves; `using LibMatrix;` in a service and `LibMatrix`/`ArcaneLibs` types in the app or an app test no longer compile (5 of 5); `dotnet publish` and the Docker image contain `LibMatrix.dll`, `LibMatrix.EventTypes.dll`, `ArcaneLibs.dll`, `SynapseAdmin.Gateways.dll`; container starts, `/login` 200, policy line logged
- [x] 2026-12-04 – [4.6] AGENTS.md (Gateway Pattern, tree); ARCHITECTURE.md §3 table and layering, ADR 0001
- [x] 2026-12-04 – Phase 4 verification: 561 gateway + 1,972 app tests green (EN and DE); same 151 warnings (all in LibMatrix/ArcaneLibs)

## Definition of Done (applies to every task)

- [ ] Code implemented according to [PLAN.md](./PLAN.md) and [AGENTS.md](./AGENTS.md) conventions
- [ ] Unit, bUnit, and/or integration tests added/updated and passing (`dotnet test`)
- [ ] Solution builds cleanly with no warnings/errors introduced (`dotnet build`)
- [ ] [SPEC.md](./SPEC.md) `[Planned]` tags finalized (and [ARCHITECTURE.md](./ARCHITECTURE.md) / localization updated if applicable)
- [ ] No secrets, tokens, or real user PII committed
