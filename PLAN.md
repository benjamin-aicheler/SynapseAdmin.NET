# Implementation Plan: Gateway namespaces and DTO names of their own (#643)

| Field | Value |
|---|---|
| **Status** | Draft |
| **Spec** | [SPEC.md](./SPEC.md) (no change: the app behaves exactly as before) |
| **Issue / Branch** | #643 / integration branch `feature/gateway-naming`, one branch `ai/feature/gateway-naming-<phase>` per phase |
| **Author(s)** | Benjamin Aicheler, Claude |
| **Created** | 2026-12-07 |
| **Last updated** | 2026-12-07 |

## 1. Summary of Approach

The gateway library (ADR 0007) still uses the app's namespaces, and its wire DTOs carry names copied from `LibMatrix`, 15 of which `LibMatrix` also declares. This plan moves every gateway type under `SynapseAdmin.Gateways…`, in the app's folder layout without the `…/Gateways` subfolders, and gives every DTO the gateway's prefix `Gateway…`. The change is mechanical: namespaces, `using` directives, type names and file names change, and nothing else. The JSON field names, the HTTP requests and every result stay the same. It reaches `main` through a temporary integration branch with one commit and one PR per phase, so each step can be reviewed on its own; [TODO.md](./TODO.md) lists every file each phase changes and how, from a dry run in which every phase built without errors.

## 2. Current State Analysis

| Area / file | Current state | Required change |
|---|---|---|
| `src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj` | `<RootNamespace>SynapseAdmin</RootNamespace>`, kept so the files moved in #645 stayed pure renames | `SynapseAdmin.Gateways` |
| Gateway namespaces | `SynapseAdmin.Infrastructure.Gateways`, `SynapseAdmin.Interfaces.Gateways`, `SynapseAdmin.Models.Requests`, `SynapseAdmin.Models.Responses`, `SynapseAdmin.Infrastructure.Serialization`; four namespaces shared with the app: `SynapseAdmin.Extensions` (`LoggingExtensions`), `SynapseAdmin.Infrastructure.Helpers` (`RoomSortKeys`), `SynapseAdmin.Interfaces` (`IHomeserverDestinationPolicy`), `SynapseAdmin.Models` (the three exceptions) | Everything under `SynapseAdmin.Gateways` (§4.1); no namespace spans both assemblies |
| Gateway folders | `Infrastructure/Gateways/` (9 files), `Interfaces/Gateways/` (3 files) | Both move up one level (`git mv`) |
| Wire DTOs | 72 types to rename: 66 top-level DTOs in `Models/Requests/` and `Models/Responses/` (52 `SynapseAdmin…`, 1 `Synapse…`, 13 without a prefix) and 6 nested types that repeat the `SynapseAdmin…` prefix. 15 top-level names also exist in `LibMatrix`: 13 in `LibMatrix.Homeservers.ImplementationDetails.Synapse.Models`, `MatrixEventResponse` in `LibMatrix` (imported next to the DTO namespace in `MatrixAuthGateway.cs` and `SynapseAdminGatewayCharacterizationTests.cs`) and `LoginResponse` in `LibMatrix.Responses` | All 72 renamed by one rule (§4.2) |
| Gateway tests | All 11 files in namespace `SynapseAdmin.Tests`, the app tests' namespace | `SynapseAdmin.Gateways.Tests` |
| Shared test support | `tests/SynapseAdmin.TestSupport` uses `SynapseAdmin.Tests.TestSupport`, the namespace of the app tests' own doubles | `SynapseAdmin.TestSupport`; the app tests' own doubles keep `SynapseAdmin.Tests.TestSupport` |
| `AppBoundaryTests`, `GatewayAssemblyBoundaryTests` | Name four gateway namespaces and six gateway types as strings | The strings follow the moves; at the end, the app check covers everything under `SynapseAdmin.Gateways` |
| Docs | AGENTS.md (structure, Gateway Pattern, the pitfall "Gateway DTO Names Shared with `LibMatrix`", DTO names in several rules), ARCHITECTURE.md (§3, ADR 0007 "namespaces unchanged … deferred (#643)"), CODEREVIEWTEMPLATE.md (`MediaDownload`) | Follow the new names; new ADR 0008; the pitfall goes |

## 3. Alternatives Considered

| Option | Pros | Cons | Decision |
|---|---|---|---|
| **Layout A:** only the namespaces change, folders stay | No file moves | `SynapseAdmin.Gateways.Infrastructure.Gateways`, interfaces split over two namespaces | ❌ |
| **Layout B:** library layout (public API in `SynapseAdmin.Gateways`, `Implementations/`, `Exceptions/`) | One `using` for the whole API | Gateway stops following the app's layout; every placement rule in AGENTS.md changes | ❌ |
| **Layout C:** the app's layout under `SynapseAdmin.Gateways`, without the `…/Gateways` subfolders | Folder = namespace; one placement rule for both projects; only 12 files move | The four formerly shared namespaces need explicit `using`s in the app | ✅ |
| Prefix `SynapseGateway…` | Says "Synapse" and "gateway" | Average name 34.7 characters (today 30.4) | ❌ |
| Prefix `Synapse…` | Same length as `Gateway…` | Wrong for the Client-Server DTOs; `LibMatrix` has 35 `Synapse…` types (lookalikes such as `SynapseEventJson`); doesn't say who owns the type; `SynapseVersionResponse` would be the one exception | ❌ |
| `Matrix…` for Client-Server DTOs | Names the API | Back in `LibMatrix`'s naming space (`MatrixEventResponse`, `MatrixEvent` exist there); `LoginResponse` and `MatrixEventResponse` serve both APIs; the API behind a read is the gateway's choice, not the app's | ❌ |
| No prefix | Shortest (20.7) | Doesn't mark ownership; `SynapseAdminEvent` → `Event`; two clashes stay | ❌ |
| **Prefix `Gateway…`** | Average 27.7, shorter than today; marks ownership; no `LibMatrix` type starts with it; matches `GatewayConstants`, `GatewayCallExtensions` | Three names grow (`GatewayMatrix…`) | ✅ |
| Mechanical names plus corrected names (e.g. `MatrixEventResponse` → `GatewayStateEvent`) | Better names | Not 1:1 with the old names, needs a decision per name | ❌ mechanical only |
| Delivery: PRs straight into `main` | No workflow change | `main` half renamed in between | ❌ |
| **Delivery: integration branch, one commit and one PR per phase** | Each phase reviewed on its own; `main` changes once | Temporary CI trigger, final merge PR | ✅ |
| Delivery: one generated PR | One review | ≈ 1,300 lines, far above REFACTOR_RULES' 200-line target | ❌ |

## 4. Technical Design

### 4.1 Namespaces and folders (layout C)

| Folder (after) | Namespace before | Namespace after |
|---|---|---|
| `Extensions/` | `SynapseAdmin.Extensions` | `SynapseAdmin.Gateways.Extensions` |
| `Infrastructure/` (from `Infrastructure/Gateways/`) | `SynapseAdmin.Infrastructure.Gateways` | `SynapseAdmin.Gateways.Infrastructure` |
| `Infrastructure/Helpers/` | `SynapseAdmin.Infrastructure.Helpers` | `SynapseAdmin.Gateways.Infrastructure.Helpers` |
| `Infrastructure/Serialization/` | `SynapseAdmin.Infrastructure.Serialization` | `SynapseAdmin.Gateways.Infrastructure.Serialization` |
| `Interfaces/` (with the 3 files from `Interfaces/Gateways/`) | `SynapseAdmin.Interfaces.Gateways`, `SynapseAdmin.Interfaces` | `SynapseAdmin.Gateways.Interfaces` |
| `Models/` | `SynapseAdmin.Models` | `SynapseAdmin.Gateways.Models` |
| `Models/Requests/` | `SynapseAdmin.Models.Requests` | `SynapseAdmin.Gateways.Models.Requests` |
| `Models/Responses/` | `SynapseAdmin.Models.Responses` | `SynapseAdmin.Gateways.Models.Responses` |
| `tests/SynapseAdmin.Gateways.Tests/` | `SynapseAdmin.Tests` | `SynapseAdmin.Gateways.Tests` |
| `tests/SynapseAdmin.TestSupport/` | `SynapseAdmin.Tests.TestSupport` | `SynapseAdmin.TestSupport` |

Rules for the `using` directives, applied per file:

- A namespace that only the gateway used (`SynapseAdmin.Models.Requests`, `.Models.Responses`, `.Infrastructure.Gateways`, `.Interfaces.Gateways`, `.Infrastructure.Serialization`) is replaced wherever it appears: `using` lines, `@using` in `_Imports.razor`, fully qualified names and strings (the boundary tests' namespace and type names).
- A formerly shared namespace: a file that uses one of the moved types gets the new `using`. In the gateway and its tests, the old `using` is replaced (that namespace no longer exists there), or removed when the new one is already there. In the app and the app tests, the old `using` is replaced when the file uses nothing else from it, and kept, with the new one right after it, when the file still uses app types from it. The dry run checked each kept `using` by deleting it and building: all of them are needed.
- A file that names a moved type only in a doc comment and couldn't see its namespace before gets nothing: that `cref` didn't resolve before and doesn't after (`IHomeserverDestinationPolicy.cs`, `IHomeserverDiscoveryClient.cs`, `IMatrixAuthGateway.cs`).
- A new `using` goes right after the old one it pairs with, or else after the file's last `using`.

### 4.2 DTO names

- Every type in `Models/Requests/` and `Models/Responses/` is renamed: a leading `SynapseAdmin` or `Synapse` becomes `Gateway`; a name without either gets `Gateway` in front. The rest of the name stays, `Result` and `Response` suffixes included. Nested types that repeat the prefix follow the same rule (`SynapseAdminRoomListResult.SynapseAdminRoomListResultRoom` → `GatewayRoomListResult.GatewayRoomListResultRoom`); nested types without it keep their names (`MediaInfo`, `WhoisDevice`, `WhoisSession`, `WhoisConnection`, `CurrentBackgroundUpdate`, `RoomStatistic`, `UserMediaStatistic`, `PublicRoomListItem`).
- A file named after a renamed type gets the new name (`git mv`); a file with several types follows the same rule (`SynapseAdminDeviceRequests.cs` → `GatewayDeviceRequests.cs`, `MediaDownload.cs` → `GatewayMediaDownload.cs`).
- Not renamed: the exceptions, the interfaces, `MatrixAuthGateway`, `HomeserverDiscoveryClient`, `GatewayConstants`, `GatewayServiceCollectionExtensions`, `RoomSortKeys`, `LoggingExtensions` and the internal gateway classes (`SynapseAdminGateway` is the gateway for Synapse's Admin API, not a DTO).
- A name is replaced as a whole word (`SynapseAdminUserDevice` doesn't touch `SynapseAdminUserDeviceListResult`), in code, doc comments and test code. An occurrence qualified by a `LibMatrix` namespace or on a line that mentions `LibMatrix` is left alone and listed in TODO.md for review.
- Checked before the dry run: the 72 new names are unique, no identifier in `src/` or `tests/` uses one yet, and no `LibMatrix`, `LibMatrix.EventTypes` or `ArcaneLibs` type has one. No other public gateway type shares a name with an SDK type.
- The full map, old → new, is in TODO.md.

### 4.3 Guard tests

A new test class `GatewayNamingTests` in the gateway tests (phase 2) states the target, and lists what is still pending, so every phase visibly shrinks the lists:

1. `EveryType_LivesUnderSynapseAdminGateways`: every gateway type whose namespace starts with `SynapseAdmin` starts with `SynapseAdmin.Gateways` (compiler-generated types excluded). Pending: the nine namespaces of §4.1's "before" column.
2. `EveryDto_IsNamedForTheGateway`: every public top-level type in `….Models.Requests` and `….Models.Responses` starts with `Gateway`, and no nested one starts with `Synapse`. Pending: the 72 old names.
3. `NoPublicType_SharesANameWithTheSdk`: no public top-level gateway type has the simple name of a public top-level type in `LibMatrix`, `LibMatrix.EventTypes` or `ArcaneLibs`. Pending: the 15 clashes.

Each test asserts that the set it finds **equals** its pending list, so a phase that moves or renames something must remove those entries in the same commit, and a phase can't move more than it says. Phase 12 deletes the then empty lists, so the tests assert that nothing is left, and turns `AppBoundaryTests.App_DefinesNoTypeInTheGatewayNamespaces` into a check for every namespace under `SynapseAdmin.Gateways` instead of a list of four.

### Components affected

- `src/SynapseAdmin.Gateways` (all files), `src/SynapseAdmin` (the files that use gateway types), `tests/SynapseAdmin.Gateways.Tests`, `tests/SynapseAdmin.Tests`, `tests/SynapseAdmin.TestSupport`, AGENTS.md, ARCHITECTURE.md, CODEREVIEWTEMPLATE.md.

### Data model changes

- None. `System.Text.Json` binds by `[JsonPropertyName]` and property name, never by type name; no type name is stored (no polymorphic JSON, no type names in `ProtectedLocalStorage`, `IMemoryCache` keys or the Data Protection key ring; `AesXmlDecryptor` is in the app and doesn't move).

### API / interface changes

- The gateway assembly's public types get new namespaces and the DTOs new names. Its only consumers are the app and the tests in this repository, which change in the same commits. Member names, signatures, nullability, defaults and JSON attributes stay the same.

### Configuration / feature flags

- None. `appsettings.json` names no gateway namespace (checked), so log filtering is unchanged. The log category of a gateway class changes with its namespace (for example `SynapseAdmin.Infrastructure.Gateways.SynapseAdminGateway` → `SynapseAdmin.Gateways.Infrastructure.SynapseAdminGateway` in Serilog's `SourceContext`), and so do the full names of the gateway's exceptions in logged stack traces.

## 5. Implementation Steps

Each phase is one branch `ai/feature/gateway-naming-<phase>` from the integration branch, **one commit**, one PR into `feature/gateway-naming`, and the owner's review before the next phase starts. Every phase builds and passes `dotnet test` on its own. A phase applies exactly the changes TODO.md lists for it; if the code changed since the dry run (a merge from `main`), the changed files are added to TODO.md first.

| # | Phase (branch suffix) | Content | Size in the dry run |
|---|---|---|---|
| 0 | `plan` | PLAN.md, TODO.md | Markdown only |
| 1 | `ci` | Skipped (owner's decision, 2026-12-07): no CI trigger; the phase PRs are checked by the local build and test, CI runs on the final PR into `main` | — |
| 2 | `guards` | `GatewayNamingTests` with the full pending lists (§4.3) | 1 new file, +183 |
| 3 | `ns-dto` | `SynapseAdmin.Models.Requests` / `.Responses` → `SynapseAdmin.Gateways.Models.Requests` / `.Responses` | 128 files, +155 −157 |
| 4 | `ns-infra` | `Infrastructure/Gateways/` and `Interfaces/Gateways/` up one level; `SynapseAdmin.Infrastructure.Gateways`, `.Interfaces.Gateways`, `.Infrastructure.Serialization` → `SynapseAdmin.Gateways.…` | 77 files (12 renames), +96 −99 |
| 5 | `ns-shared` | `LoggingExtensions`, `RoomSortKeys`, `IHomeserverDestinationPolicy` and the three exceptions to `SynapseAdmin.Gateways.…`; `RootNamespace` | 56 files, +63 −44 |
| 6 | `ns-tests` | Gateway tests → `SynapseAdmin.Gateways.Tests`; shared test support → `SynapseAdmin.TestSupport` | 34 files, +36 −24 |
| 7 | `dto-users` | User, device, redaction, account validity, experimental features DTOs | 35 files (15 renames), +215 −234 |
| 8 | `dto-rooms` | Room list, deletion, members, state, hierarchy, messages, events, purge, join, make admin, statistics | 46 files, +291 −321 |
| 9 | `dto-media` | User and room media, media deletion, metadata, cache purge, statistics, download, byte range | 37 files, +179 −190 |
| 10 | `dto-server` | Registration tokens, event reports, federation, server notices, background updates, server version | 36 files, +168 −188 |
| 11 | `dto-client` | Login, discovery endpoints, Matrix event, public room directory, room invite | 26 files, +48 −55 |
| 12 | `guards-final` | Empty pending lists removed; `AppBoundaryTests` checks the whole `SynapseAdmin.Gateways` namespace | 2 files |
| 13 | `docs` | AGENTS.md, ARCHITECTURE.md (§3, layering rules, new ADR 0008, ADR 0007 row's deferral note), CODEREVIEWTEMPLATE.md | Markdown only |
| F | `final` | PLAN.md and TODO.md reset to their templates; then the PR `feature/gateway-naming` → `main`, merged with a merge commit (no squash) | — |

Verification for every code phase (2–12):

- `dotnet build`: 0 errors, and no warning in `src/` or `tests/` that wasn't there before (the dry run's builds kept the warning count at 151, all from `LibMatrix/`).
- `dotnet test`: both test projects pass; in phase 2 and later, `GatewayNamingTests` passes with the phase's lists.
- `git show -M --stat`: every moved file shows as a rename.
- The phase's diff contains only the changes TODO.md lists for it (namespace lines, `using` lines, type names, file names, the pending-list entries).

## 6. Testing Strategy

- **Unit & bUnit component tests:** unchanged in content; only `using` lines, namespaces and type names change. They prove the app behaves as before.
- **Wire format:** the gateway characterization tests that assert request bodies byte for byte stay unchanged in content, among them the numeric and string `next_token` handling, the explicit `null`s of a registration token update and the omitted `null`s of a room deletion (`SynapseAdminGatewayCharacterizationTests`). They pass after every phase, which shows that renaming the types changed no JSON.
- **Boundary and guard tests:** `GatewayAssemblyBoundaryTests`, `AppBoundaryTests` and the new `GatewayNamingTests` (§4.3).
- **Integration tests:** `WebApplicationFactory` tests run unchanged.
- **Manual / homeserver tests:** a smoke test of the integration branch against a homeserver before the final PR (login, user list, room details, media preview), since only names changed.
- **Byte-identical DLL check:** not applicable: type and namespace names are part of the assembly.

## 7. Rollout & Rollback

- **Deployment approach:** one merge commit into `main`; the next release ships it. No configuration, data or deployment change.
- **Migration steps:** none. Stored sessions, cookies and the Data Protection key ring are unaffected.
- **Rollback plan:** revert the merge commit.
- **Monitoring after release:** log lines of gateway classes carry the new category names (§4 Configuration); anyone filtering logs by the old category text has to update the filter. The release notes mention it.

## 8. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| A rename reaches a `LibMatrix` type or a word that isn't the type | Whole-word replacement from an explicit map; occurrences next to `LibMatrix` are left alone and listed for review; the compiler rejects a wrong type |
| A type name in a string changes behavior | The dry run lists every replacement inside a string literal; the only ones are the boundary tests' type names |
| A `using` left behind that is no longer needed, or one missing | Each kept `using` was checked in the dry run by deleting it and building; the build fails on a missing one |
| Branch drifts from `main` during review | Merge `main` into the integration branch (never rebase); re-run the phase's script on changed files and add them to TODO.md |
| Log filters on old category names | None in the repository; release note (§7) |
| Large diffs hide a non-mechanical change | One commit per phase, each limited to the changes TODO.md lists; guard lists show exactly what each phase moved |
| `dto-users` and `dto-rooms` exceed REFACTOR_RULES' 200-line target (≈ 450 and ≈ 610 changed lines) | Every changed line swaps one name for another, listed per file in TODO.md; split a phase by DTO if its review gets too long |

## 9. Open Questions

- [ ] None.

## 10. Progress Notes

| Date | Note |
|---|---|
| 2026-12-07 | Dry run on a copy of `main` @ 9fc2472, phases 2–12 in order (3–11 by script): every phase built with 0 errors and no new warning (151, all in `LibMatrix/`), `GatewayNamingTests` and `GatewayAssemblyBoundaryTests` passed after each phase, and the full suite passed after phase 12 (564 gateway tests, 1,985 app tests). Each `using` the rules keep next to a new one was checked by deleting it and building: all are needed. No occurrence of an old name sits next to a `LibMatrix` reference, and none is in a string literal. TODO.md lists the dry run's changes per file. |
| 2026-12-07 | Phase 1 skipped (owner): the workflows keep their `main`-only triggers, so the phase PRs run no CI. Each phase's local `dotnet build` and `dotnet test` are its check; CI runs on the final PR into `main`. |
