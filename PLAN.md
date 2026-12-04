# Implementation Plan: Gateway Layer as Its Own Project

| Field | Value |
|---|---|
| **Status** | In Progress |
| **Spec** | [SPEC.md](./SPEC.md) (no change: no behavior changes) |
| **Issue / Branch** | none / integration branch `feature/gateway-project`, one PR per phase into it |
| **Author(s)** | Benjamin Aicheler, Claude |
| **Created** | 2026-11-28 |
| **Last updated** | 2026-12-04 |

## 1. Summary of Approach

Move the gateway layer from `src/SynapseAdmin` into a new class library `src/SynapseAdmin.Gateways` in the same solution and repository, and move its tests into `tests/SynapseAdmin.Gateways.Tests`. The work is a behavior-preserving refactor ([REFACTOR_RULES.md](./REFACTOR_RULES.md)).

What the gateway project is, as decided on 2026-12-01 (decision 4 added later the same day):

1. **A Synapse compatibility gateway.** Every operation behaves as the [Synapse Admin API reference](./synapse-admin-api-2026-11-23.md) describes, whatever the server. The gateway corrects another server's deviation, or refuses the operation with `OperationNotSupportedByHomeserverException` before sending anything. `TuwunelAdminGateway`, `GenericMatrixGateway` and the brand probe in `MatrixAuthGateway` belong to it. This is today's rule "Synapse Admin API as the Contract" (AGENTS.md, ADR 0006), which becomes the project's own contract.
2. **It doesn't decide where it may connect.** The app decides: `HomeserverDestinationPolicy` (the allowlist, `HOMESERVER_ALLOWLIST`, the internal address ranges, the cleartext rules) stays in the app. The gateway keeps the hook `IHomeserverDestinationPolicy` and calls it wherever it connects during discovery and login: the entered URL, every `.well-known` hop, every redirect and every resolved IP. It has no default policy, so a caller must always pass one.
3. **Its tests are a project of their own**, `tests/SynapseAdmin.Gateways.Tests`.
4. **Only the gateway knows `LibMatrix` and `ArcaneLibs`.** No type of either may leak into the web app: none in the gateway's public API (signatures, base types, DTO properties), none named in the app or its tests, and, as far as the build allows, not even visible to the app's compiler.
5. **It doesn't need an ASP.NET Core host.** It is a plain `Microsoft.NET.Sdk` class library with NuGet `PackageReference`s only, usable from any .NET 10 (or later) project: a console app, a worker, a test. The limit is `net10.0`, because `LibMatrix` and `ArcaneLibs` target only that.

The work happens on the integration branch `feature/gateway-project`. `main` doesn't change while it is open (the owner's decision), so the branch never needs `main` merged in. Each phase is one PR into the integration branch. The plan PR (Phase 0) changes nothing but `PLAN.md` and `TODO.md`. Phase 1 starts by adding the integration branch to the CI triggers, so from then on every phase PR runs CI, and by writing the integration-branch rule into AGENTS.md. When all phases are merged, one PR takes the branch into `main` with a merge commit, so the phase PRs and the 100% renames stay in the history. That PR first removes the branch from the CI triggers again.

## 2. Current State Analysis

The layer is already clean. It depends on nothing above it: no ViewModels, no `OperationResult`, no `IStringLocalizer`, no `MatrixIdHelper` or `MediaHelper`. Nothing in it uses ASP.NET Core: no `Microsoft.AspNetCore` namespace, no `HttpContext`, no `IConfiguration`. `LibMatrix` and `ArcaneLibs` don't either: `LibMatrix` references only `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions`, and `ArcaneLibs` no package at all.

| Area / file | Current behaviour | Required change |
|---|---|---|
| `Infrastructure/Gateways/*.cs` (8 files, 2,425 lines) | Gateways, factory, discovery client, media stream, constants. `TuwunelAdminGateway`, `GenericMatrixGateway`, `ResponseOwningStream` are already `internal`. `SynapseAdminGateway` and `MatrixGatewayBase` are `public`, although no app code names them, and they are the only place where a `LibMatrix` type shows in the public API: both constructors take `AuthenticatedHomeserverGeneric`, and `MatrixGatewayBase` has a `protected` field of that type. | Move (Phase 1). `internal` (Phase 3). |
| `Interfaces/Gateways/*.cs` (3 files) | `IMatrixGateway`, `IMatrixAuthGateway`, `IHomeserverDiscoveryClient`. Signatures use only DTOs and BCL types. | Move (Phase 1). |
| `Models/Requests/*.cs` (16), `Models/Responses/*.cs` (44) | Wire DTOs, `System.Text.Json` only, no `LibMatrix` type. The gateway interfaces use 49 of them, all named `SynapseAdmin…`. 16 of these names also exist in `LibMatrix.Homeservers.ImplementationDetails.Synapse.Models.*` (e.g. `SynapseAdminRoomListResult`, `SynapseAdminUserMediaResult`); no file in `src/` or `tests/` imports that namespace today. `MediaDownload` lives here. | Move (Phase 1). |
| `Models/OperationNotSupportedByHomeserverException.cs`, `HomeserverNotAllowedException.cs`, `HomeserverRateLimitedException.cs` | Thrown by the gateways (and by the app's policy, for `HomeserverNotAllowedException`), caught by services and controllers (12 files). | Move (Phase 1): part of the gateway contract. |
| `Interfaces/IHomeserverDestinationPolicy.cs` | Four members. The gateway calls `EnsureEntryAllowed`, `EnsureHopAllowed` and `IsAddressAllowed`. `HasAllowlist` and `Describe()` are used only by the policy class itself, by `Program.cs` (startup log, on the concrete type) and by `HomeserverDestinationPolicyTests` (on the concrete type). | Move (Phase 1). Remove `HasAllowlist` and `Describe()` from the interface (Phase 3); the class keeps both as public members. |
| `Infrastructure/Security/HomeserverDestinationPolicy.cs` | The rules and `HOMESERVER_ALLOWLIST` parsing. No configuration dependency: `Program.cs` reads the setting and calls `FromConfiguration(string?)`. | **Stays in the app** (decision 2). |
| `Infrastructure/Helpers/RoomSortKeys.cs` | Used by `TuwunelAdminGateway` and `RoomService`. | Move (Phase 1), stays `public`. |
| `Infrastructure/Serialization/JsonStringConverter.cs` | Used only by `SynapseAdminGateway` and `JsonStringConverterTests`. | Move (Phase 1). `internal` (Phase 3). |
| `Extensions/LoggingExtensions.cs` | `SanitizeForLogging`, used twice by `HomeserverDiscoveryClient` and in 23 app files. | Move (Phase 1), stays `public`. |
| App use of `LibMatrix` / `ArcaneLibs` | Outside the moved files: only `Program.cs` (`AddRoryLibMatrixServices`). Nothing in services, controllers or components names or inspects a `LibMatrix` exception (no `MatrixException`, `LibMatrixException` or `errcode` check). App tests: `MediaRangeForwardingTests` (`AuthenticatedHomeserverGeneric`, `HomeserverResolverService.WellKnownUris`); the other three test files that use `LibMatrix` move to the gateway tests. `LibMatrix` reaches the app's compiler transitively through the project references. | Phase 2 (step 2.5), Phase 4 (steps 4.3 to 4.5). |
| `Program.cs` | Calls `AddRoryLibMatrixServices` (the only `LibMatrix` use left in the app), then registers the policy, `HomeserverDiscoveryClient` (singleton) and `MatrixAuthGateway` (scoped). Nothing resolves the `LibMatrix` services, and `LibMatrix` reads `RoryLibMatrixConfiguration.AppName` nowhere: the login path deliberately doesn't use them (AGENTS.md Boundaries). | Phase 4: `AddMatrixGateways(policy)` replaces the gateway registrations; `AddRoryLibMatrixServices` goes. |
| `SynapseAdmin.csproj` | Web SDK. References `LibMatrix` and `LibMatrix.EventTypes` directly. `InternalsVisibleTo SynapseAdmin.Tests`. | Phase 1: reference the gateway project instead of `LibMatrix`. |
| `src/SynapseAdmin/Dockerfile` | Restore layer copies `SynapseAdmin.csproj` and `LibMatrix/`. | Phase 1: also copy the gateway csproj. |
| `SynapseAdmin.NET.slnx` | `src/SynapseAdmin`, `tests/SynapseAdmin.Tests`, the `LibMatrix` projects. | Phase 1 and 2: add the new projects. |
| Tests | Pure gateway tests: `SynapseAdminGatewayCharacterizationTests` (2,930 lines), `MatrixAuthGatewayProbeTests`, `MatrixAuthGatewayRateLimitTests`, `GenericMatrixGatewayTests`, `JsonStringConverterTests`. Mixed: `HomeserverDestinationPolicyTests` (policy rules plus discovery-client tests: URL normalization, sanitized logging, upstream rate limit), `UserMediaPaginationTests` (two gateway tests, the compatibility JSON options and the URL builders, next to `UserService` tests), `SecurityInfrastructureTests` (one `MatrixAuthGateway` test). `MediaRangeForwardingTests` runs controller and gateway end to end, and builds the internal `GenericMatrixGateway` itself; after the split it would be the only app test that needs the gateway's internals. The two largest gateway test files host their fake homeserver on Kestrel (`WebApplication.CreateSlimBuilder`). | Phase 2. |
| `.github/workflows/dotnet.yml`, `docker-image.yml` | `pull_request` triggers only for `main`, so PRs into the integration branch get no CI. For a pull request, neither workflow pushes or signs an image. | Step 1.0: add `feature/gateway-project`; removed again in step F.1. CodeQL stays on `main` only. |
| `.github/dependabot.yml` | NuGet directories `/src/SynapseAdmin`, `/tests/SynapseAdmin.Tests`. | Phase 1 and 2: add each new project that has `PackageReference`s. Dependabot reads only the default branch, so this takes effect after the final merge. |

**What nothing depends on:** Data Protection writes only `AesXmlDecryptor`'s type name into the key files, and that class stays. `System.Text.Json` doesn't record assembly names. Log categories are full type names without the assembly, so they stay the same as long as namespaces do. Theme discovery scans the app assembly, and the themes stay there.

## 3. Alternatives Considered

| Option | Pros | Cons | Decision |
|---|---|---|---|
| A: Separate repository now | Maximum reuse signal. | No known consumer. Every feature (#587, #588, #605, #606) changes gateway, service, UI, tests and SPEC §10 together, so each would become two PRs plus a version bump. A second submodule or package to keep in sync next to `LibMatrix`. | ❌ rejected (revisit when a consumer exists) |
| B: Project in the same solution, namespaces unchanged | Moved files stay byte-identical: git shows 100% renames. No consumer `using` changes, log categories unchanged. Small, reviewable diff. | Namespaces such as `SynapseAdmin.Models` and `SynapseAdmin.Interfaces` are split across two assemblies. | ✅ chosen |
| B′: As B, but rename namespaces to `SynapseAdmin.Gateways.*` | Namespace matches the assembly. | Touches `using` lines in about 100 app and test files and changes the log category of `HomeserverDiscoveryClient`. | ❌ deferred: separate mechanical pass if the project ever moves out |
| C: `FrameworkReference Microsoft.AspNetCore.App` in the gateway project | No new NuGet packages. | The gateway could then use ASP.NET Core types and would need an ASP.NET Core runtime (decision 5). | ❌ rejected |
| D: Policy implementation in the gateway project | Discovery client and rules in one unit. | The gateway would decide where it connects (decision 2). | ❌ rejected |
| E: App wraps the gateway's `HttpClient` with its own handler instead of a policy hook | Gateway knows nothing about destinations at all. | Redirect handling and the resolved-IP check move into new code: a security redesign, not a move. The entry/hop distinction would be lost. | ❌ rejected |
| F: Gateway test project without ASP.NET Core | Its build would prove decision 5. | The Kestrel fake homeservers of 3,300 lines of characterization tests would need rewriting, which REFACTOR_RULES forbids for tests that guard a refactor. Decision 5 is about the gateway, not its tests. | ❌ rejected: the proof is boundary test (a) |
| G: Third shared project for `LoggingExtensions`, the exceptions, `RoomSortKeys` | Gateway project holds only gateway code. | Three projects for about 2,500 lines; the helpers are tiny and have no dependencies. | ❌ rejected |
| H: Boundary checks with NetArchTest | Expressive rules. | New NuGet dependency; BCL reflection and a source scan are enough. | ❌ rejected |

## 4. Technical Design

### New projects

**`src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj`**, a sibling of `src/SynapseAdmin` and never inside it, because the app's default glob would compile the files twice:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>SynapseAdmin</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <!-- IMemoryCache and AddMemoryCache. No FrameworkReference: the library must not need an ASP.NET Core host. -->
    <PackageReference Include="Microsoft.Extensions.Caching.Memory" Version="10.0.x" />
    <!-- ILogger<T>, IServiceCollection: already in the graph through LibMatrix; referenced directly because the project uses them itself. -->
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="10.0.x" />
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="10.0.x" />
  </ItemGroup>
  <ItemGroup>
    <!-- Implicit usings of the Web SDK that the moved files rely on; keeps them byte-identical. -->
    <Using Include="Microsoft.Extensions.Logging" />
    <Using Include="System.Net.Http.Json" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\LibMatrix\LibMatrix\LibMatrix.csproj" />
    <ProjectReference Include="..\..\LibMatrix\LibMatrix.EventTypes\LibMatrix.EventTypes.csproj" />
  </ItemGroup>
  <ItemGroup>
    <!-- SynapseAdmin.Tests only until step 2.6: until then the gateway tests still live there. -->
    <InternalsVisibleTo Include="SynapseAdmin.Tests" />
    <InternalsVisibleTo Include="SynapseAdmin.Gateways.Tests" />
  </ItemGroup>
</Project>
```

`10.0.x` stands for the exact versions the app's shared framework ships at the time of Phase 1 (the same versions LibMatrix pins, or newer), so the app's build doesn't downgrade anything. Adding these three packages is the NuGet change this plan asks approval for.

**`tests/SynapseAdmin.Gateways.Tests/SynapseAdmin.Gateways.Tests.csproj`** (Phase 2): xUnit, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`, `coverlet.collector` at the versions `SynapseAdmin.Tests` uses, `FrameworkReference Microsoft.AspNetCore.App` for the Kestrel fake homeservers only, references to the gateway project and `SynapseAdmin.TestSupport`. No reference to the app, MudBlazor or bUnit.

**`tests/SynapseAdmin.TestSupport/SynapseAdmin.TestSupport.csproj`** (Phase 2): `RecordingLogger<T>` moved from `tests/SynapseAdmin.Tests/TestSupport/`, namespace unchanged. Both test projects reference it; #459 forbids a second copy. Only what both test projects need moves; `KeyLocalizer`, `ResultAssert`, `BunitDefaults` and `Stub` stay.

### Folder layout of the gateway project

Mirrors today's paths, so folders and namespaces stay aligned:

```text
src/SynapseAdmin.Gateways/
├── Extensions/LoggingExtensions.cs
├── Infrastructure/
│   ├── Gateways/            # 8 files (+ GatewayServiceCollectionExtensions in Phase 4)
│   ├── Helpers/RoomSortKeys.cs
│   └── Serialization/JsonStringConverter.cs
├── Interfaces/
│   ├── Gateways/            # 3 files
│   └── IHomeserverDestinationPolicy.cs
└── Models/
    ├── HomeserverNotAllowedException.cs
    ├── HomeserverRateLimitedException.cs
    ├── OperationNotSupportedByHomeserverException.cs
    ├── Requests/            # 16 files
    └── Responses/           # 44 files
```

78 files. Staying in the app: `Infrastructure/Helpers/MatrixIdHelper`, `MediaHelper`, `SupportedCultures`; `Infrastructure/Security/` (`HomeserverDestinationPolicy`, `ClientIdentity*`, `MatrixClaimTypes`); `DataProtection/`, `Themes/`; `Models/OperationResult.cs` and `ViewModels/`; every service interface.

### Dependency direction after the change

```text
SynapseAdmin (Blazor app) ──────────► SynapseAdmin.Gateways ──► LibMatrix ──► ArcaneLibs
   ▲  implements IHomeserverDestinationPolicy ┘   (no ASP.NET Core)
SynapseAdmin.Tests ──► app, gateway (public API only), TestSupport
SynapseAdmin.Gateways.Tests ──► gateway (incl. internals), TestSupport   (never the app)
```

### Data model changes

None. No DTO or JSON changes, no persisted names (key ring, cookies and `ProtectedLocalStorage` are unaffected).

### API / interface changes

- **Phase 1 and 2:** none.
- **Phase 3:**
  - `SynapseAdminGateway`, `MatrixGatewayBase` and `JsonStringConverter` go from `public` to `internal`. No app code names them.
  - `IHomeserverDestinationPolicy` keeps only `EnsureEntryAllowed`, `EnsureHopAllowed` and `IsAddressAllowed`. `HomeserverDestinationPolicy` keeps `HasAllowlist` and `Describe()` as its own public members, so `Program.cs` and the tests are unchanged. The interface's doc comment loses the app's rules (allowlist, address ranges) and describes only when the gateway calls each member and that a refusal throws `HomeserverNotAllowedException`.
- **Phase 4:** `GatewayServiceCollectionExtensions.AddMatrixGateways(this IServiceCollection, IHomeserverDestinationPolicy)` in the gateway project: `AddMemoryCache()` (adds nothing if the app already registered it), the policy instance (singleton), `HomeserverDiscoveryClient` (singleton) and `MatrixAuthGateway` (scoped), the lifetimes `Program.cs` uses today. A null policy throws `ArgumentNullException`. Without DI, `new HomeserverDiscoveryClient(policy, logger)` and `new MatrixAuthGateway(discovery, cache)` stay public.

### Configuration / feature flags

None. `HOMESERVER_ALLOWLIST` is still read in `Program.cs`.

## 5. Implementation Steps

Pre-flight for each phase: `dotnet build` and `dotnet test` pass on the phase branch before any edit (REFACTOR_RULES §4). Each phase branch starts from `feature/gateway-project` (`ai/feature/gateway-project-<phase>`) and its PR targets that branch.

### Phase 0: Plan (PR into `feature/gateway-project`)

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 0.1 | This plan and the [TODO.md](./TODO.md) checklist, nothing else. It gets no CI (Markdown only). | `PLAN.md`, `TODO.md` | — |

### Phase 1: Move (mechanical)

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 1.0 | CI for the integration branch, as the PR's first commit: add `feature/gateway-project` to the `pull_request` branches of `dotnet.yml` and `docker-image.yml`, with a comment that F.1 removes it. A `pull_request` run takes its workflow from the PR's merge commit, so this PR already runs CI. AGENTS.md Workflow gets an "Integration Branches" rule: a large change that has to reach `main` as a whole may use a temporary integration branch `feature/<name>`, with one PR per phase into it (`ai/feature/<name>-<phase>`); while it exists, its name is in those `pull_request` triggers; merge `main` into it when `main` changes, never rebase it; take it into `main` with a merge commit (no squash), after removing it from the triggers. The rule names no branch, so it stays correct after the merge. | `.github/workflows/dotnet.yml`, `.github/workflows/docker-image.yml`, `AGENTS.md` | CI runs on the Phase 1 PR |
| 1.1 | Create the gateway project as in §4 and add it to the solution under `/src/`. | `src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj`, `SynapseAdmin.NET.slnx` | `dotnet build` |
| 1.2 | `git mv` the 78 files of §4 to the same relative paths under `src/SynapseAdmin.Gateways/`. No edit to any moved file. | §2 table | `git diff --cached -M --stat` shows only renames (`R100`) and the project files |
| 1.3 | Replace the app's `LibMatrix` references with the gateway project; add a direct gateway reference to `SynapseAdmin.Tests` (it uses the gateway's internals). | `SynapseAdmin.csproj`, `SynapseAdmin.Tests.csproj` | `dotnet build`, same warning count as before |
| 1.4 | Add any further `<Using>` item the build asks for; never edit a moved file to fix a missing using. | gateway csproj | `dotnet build` |
| 1.5 | Dockerfile restore layer: `COPY src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj src/SynapseAdmin.Gateways/` before `dotnet restore`. | `src/SynapseAdmin/Dockerfile` | `docker compose -f docker-compose.build.yml build`; the image contains `SynapseAdmin.Gateways.dll` |
| 1.6 | Dependabot: add `/src/SynapseAdmin.Gateways`. | `.github/dependabot.yml` | — |
| 1.7 | Full test run, also under `LANG=de_DE.UTF-8`. | — | Same test count as before, all green |
| 1.8 | Smoke run: `dotnet run`, log in against a test homeserver, open dashboard, a user, a room, a media preview. | — | Pages load; log categories unchanged (`SynapseAdmin.Infrastructure.Gateways.HomeserverDiscoveryClient`) |
| 1.9 | Docs: AGENTS.md (Project Structure tree, Tech Stack row for the projects, gateway paths in "N-Tier Separation" and "Gateway Pattern"); ARCHITECTURE.md §3 (component locations) and §9 ADR 0007 "Gateway layer as its own assembly in the same repository": the five decisions of §1, rejected options A, C, D, E, namespaces kept (B′ deferred). | `AGENTS.md`, `ARCHITECTURE.md` | Links resolve |

### Phase 2: Gateway test project (mechanical)

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 2.1 | Create `tests/SynapseAdmin.TestSupport` and `git mv` `RecordingLogger.cs` into it; reference it from `SynapseAdmin.Tests`. | new csproj, `SynapseAdmin.Tests.csproj`, `.slnx` | `dotnet build`, `R100` |
| 2.2 | Create `tests/SynapseAdmin.Gateways.Tests` (§4) and add it to the solution under `/tests/`. | new csproj, `.slnx` | `dotnet build` |
| 2.3 | `git mv` the five pure gateway test files. | §2 Tests row | `R100`, `dotnet build` |
| 2.4 | Split the mixed files without changing a test body. `HomeserverDestinationPolicyTests`: the policy rule tests and the end-to-end SSRF tests (`ApprovedInternalHomeserver_…` to `LoginRedirect_IsNotFollowed`, which run the app's real policy through the discovery client) stay in the app tests, because the app is what puts the two together. The four tests that only need a homeserver they may reach (`UpstreamRateLimit_…`, `LoginMatrixError_…`, `Discover_NormalizesEnteredAndDelegatedUrls`, `Discover_LogsFailedRequestsAtDebugWithSanitizedUrl`) go to `HomeserverDiscoveryClientTests`, where the helpers `CreateGateway(allowlist)` and `CreateDiscoveryClient(allowlist, logger)` keep their signatures but build a test policy that allows the listed loopback URLs, since the gateway test project can't reference the app. The two gateway tests of `UserMediaPaginationTests`, `NumericContinuationToken_DeserializesIntoTheStringModel` (with its `GatewayProbe`) and `Urls_CarryPagingSortingAndSearchParameters`, go to `SynapseAdminGatewayUrlTests`. `MatrixAuthGateway_SlowHomeserverCreation…` with its `TestableMatrixAuthGateway` goes to `MatrixAuthGatewayCacheTests`. Before moving, search `tests/` for each moved member name in quotes (AGENTS.md "Tests Bound to Private Names"). | the three source files and three new files | Each moved test has the same name and body; the fully qualified test list across both projects equals the list before (namespaces of moved tests unchanged) |
| 2.5 | `MediaRangeForwardingTests` stays in `SynapseAdmin.Tests`: it tests `MediaController` end to end, which is app behavior. Its `UpstreamSessionService` stops building the internal `GenericMatrixGateway` and gets the gateway the way the app does: `MatrixAuthGateway.GetAuthenticatedAsync` with a `HomeserverDiscoveryClient` and the app's `HomeserverDestinationPolicy` allowing the loopback fake homeserver (as `HomeserverDestinationPolicyTests.CreateGateway` does). The fake homeserver additionally answers discovery and the capability probes like the one in `MatrixAuthGatewayProbeTests`, without the admin API, so the probe picks `GenericMatrixGateway` as before. Only the setup changes; no test body or assertion does. Its own commit, which can come first in the phase: it doesn't depend on the split. | `MediaRangeForwardingTests.cs` | All 27 tests green before and after; mutation: breaking `Range` forwarding in `MatrixGatewayBase.OpenMediaAsync` still fails them |
| 2.6 | Remove `InternalsVisibleTo SynapseAdmin.Tests` from the gateway project. The app tests now use only the gateway's public API, like the app. | gateway csproj | `dotnet build` (proves no app test needs a gateway internal), `dotnet test` |
| 2.7 | Dependabot: add `/tests/SynapseAdmin.Gateways.Tests` and `/tests/SynapseAdmin.TestSupport`. | `.github/dependabot.yml` | — |
| 2.8 | Full test run, also under `LANG=de_DE.UTF-8`. | — | Total test count unchanged, all green |
| 2.9 | Docs: AGENTS.md (Project Structure, Setup & Commands: `dotnet test` runs both projects, the "Test Doubles" note on `RecordingLogger`'s new place, the bUnit/test sections name which project holds gateway tests). | `AGENTS.md` | — |

### Phase 3: Enforce boundaries (structural)

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 3.1 | Boundary tests first, against the current state. In `SynapseAdmin.Gateways.Tests/GatewayAssemblyBoundaryTests.cs`: **(a)** the gateway assembly references neither the app assembly, nor `MudBlazor`, nor any `Microsoft.AspNetCore.*` assembly (decision 5). **(b)** No type in the gateway assembly implements `IHomeserverDestinationPolicy` (decision 2). **(c)** The concrete gateways (`SynapseAdminGateway`, `MatrixGatewayBase`, `TuwunelAdminGateway`, `GenericMatrixGateway`, `ResponseOwningStream`) and `JsonStringConverter` are not public (fails until 3.2). **(d)** `IHomeserverDestinationPolicy` has exactly the three members of §4 (fails until 3.3). **(d2)** The gateway assembly's `InternalsVisibleTo` attributes name only `SynapseAdmin.Gateways.Tests`. **(h)** No public type of the gateway assembly exposes a type from `LibMatrix`, `LibMatrix.EventTypes` or `ArcaneLibs` (decision 4): not as a base type or interface, and not in a public or protected constructor, method, property, field or event, generic arguments included (fails until 3.2). In `SynapseAdmin.Tests/AppBoundaryTests.cs`: **(e)** the app assembly defines no type in `SynapseAdmin.Infrastructure.Gateways`, `SynapseAdmin.Interfaces.Gateways`, `SynapseAdmin.Models.Requests` or `SynapseAdmin.Models.Responses`. **(f)** Source scan: no `.cs` or `.razor` file under `src/SynapseAdmin/` (without `bin/`, `obj/`) contains `ServerBrand`, except `Components/Pages/Home.razor`; the test finds the repository root by walking up to `SynapseAdmin.NET.slnx` and fails clearly if it can't. | two new test files | (a), (b), (d2), (e), (f) pass; (c), (d), (h) fail for the right reason. Mutation checks: a dummy ASP.NET Core use in the gateway, a public DTO property of a `LibMatrix` type, a policy class in the gateway, a dummy type in an old namespace in the app, a `ServerBrand` comparison in a service: each makes its test fail (restore from the content read before mutating, never `git checkout`). |
| 3.1b | The gateway's side of decision 2, in `SynapseAdmin.Gateways.Tests/DestinationPolicyHookTests.cs`: with a recording test policy, a discovery and login against a loopback fake homeserver with a `.well-known` delegation and a redirect asks the policy for the entered URL (`EnsureEntryAllowed`), each delegated and redirected URL (`EnsureHopAllowed`) and each resolved address (`IsAddressAllowed`); a refusal at any of these points stops the flow with `HomeserverNotAllowedException` before the next request. Today these calls are covered only together with the app's policy (step 2.4). | new test file | Passes against the current code; mutation: skipping one hook call in `HomeserverDiscoveryClient` makes it fail |
| 3.2 | Make `SynapseAdminGateway`, `MatrixGatewayBase` and `JsonStringConverter` `internal`. | 3 files | `dotnet build`, `dotnet test`, (c) and (h) pass |
| 3.3 | Remove `HasAllowlist` and `Describe()` from `IHomeserverDestinationPolicy` and rewrite its doc comment (§4). | `IHomeserverDestinationPolicy.cs`, `HomeserverDestinationPolicy.cs` (doc comments only, if they refer to the interface) | `dotnet build`, `dotnet test`, (d) passes |
| 3.4 | Docs: AGENTS.md "Interfaces & DI", "Gateway Pattern", "Synapse Admin API as the Contract" and "SSRF / Cleartext Policy" (concrete gateways are `internal`; the gateway only calls the app's policy; only the gateway knows `LibMatrix` and `ArcaneLibs`; the boundary tests); "Known Pitfalls": 16 gateway DTO names also exist in `LibMatrix.Homeservers.ImplementationDetails.Synapse.Models.*`, so a gateway file never imports that namespace; ARCHITECTURE.md §3 "Layering & dependency rules". | `AGENTS.md`, `ARCHITECTURE.md` | — |

### Phase 4: Gateway registration, `LibMatrix` out of the app (structural)

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 4.1 | Test first in `SynapseAdmin.Gateways.Tests`: a plain `ServiceCollection` (no host) with `AddLogging()` and `AddMatrixGateways(testPolicy)` resolves `IMatrixAuthGateway` and `IHomeserverDiscoveryClient`, with the expected lifetimes, and the passed policy instance; a null policy throws. | `GatewayServiceCollectionExtensionsTests.cs` | Fails (no extension yet) |
| 4.2 | Add `AddMatrixGateways` (§4). | `src/SynapseAdmin.Gateways/Infrastructure/Gateways/GatewayServiceCollectionExtensions.cs` | 4.1 passes |
| 4.3 | `Program.cs`: replace the three gateway registrations with `AddMatrixGateways(homeserverPolicy)`, keep the allowlist warning and the startup log line, remove `AddRoryLibMatrixServices` and `using LibMatrix.Services;`, remove the `SynapseAdmin.Infrastructure.Gateways` using if unused. | `Program.cs` | `WebApplicationFactory` tests green, incl. `AuthStateProvider_IsOneMatrixProviderPerCircuitScope`; smoke run: login against Synapse, and against Tuwunel if one is available (the probe still picks `TuwunelAdminGateway`) |
| 4.4 | Boundary test (g) in `AppBoundaryTests`: neither the app assembly's nor the app test assembly's `GetReferencedAssemblies()` contains `LibMatrix`, `LibMatrix.EventTypes` or `ArcaneLibs`. | `AppBoundaryTests.cs` | Passes. Mutation: a `LibMatrix` type used in a service makes it fail. |
| 4.5 | Keep `LibMatrix` and `ArcaneLibs` out of the app's compiler, not only out of its assembly: today they reach the app and its tests as transitive project references. Try `PrivateAssets="compile"` on the gateway's two `LibMatrix` project references first, then `DisableTransitiveProjectReferences` in the app and app test projects. Keep the option for which every check passes; if neither does, record that and rely on test (g). | gateway csproj, or `SynapseAdmin.csproj` and `SynapseAdmin.Tests.csproj` | A `using LibMatrix;` in a service no longer compiles; `dotnet build`, `dotnet test`; `dotnet publish` output and the Docker image still contain `LibMatrix.dll`, `LibMatrix.EventTypes.dll` and `ArcaneLibs.dll`; the container starts and a login works |
| 4.6 | Docs: AGENTS.md "Gateway Pattern" (only the gateway knows `LibMatrix` and `ArcaneLibs`; the app registers the gateways through `AddMatrixGateways`; how step 4.5 keeps them out of the app's compiler), "Dynamically Wired Code" if needed; ARCHITECTURE.md ADR 0001 (isolation now enforced by the assembly boundary, tests (g) and (h), and step 4.5). | `AGENTS.md`, `ARCHITECTURE.md` | — |

### Final PR: `feature/gateway-project` into `main`

| # | Step | Files / modules | Verification |
|---|---|---|---|
| F.1 | On the integration branch (last phase PR or its own small PR): remove `feature/gateway-project` and its comment from the CI triggers, reset `PLAN.md` and `TODO.md` to their templates. The AGENTS.md integration-branch rule stays. | workflows, `PLAN.md`, `TODO.md` | CI green |
| F.2 | PR `feature/gateway-project` → `main`, merged with a merge commit (no squash). Delete the integration branch afterwards. | — | CI green on the PR; Docker image builds |

## 6. Testing Strategy

- **Unit & bUnit component tests:** the existing suite is the safety net. Phases 1 and 2 change no code, so the total test count and results must match exactly. A byte-identical `SynapseAdmin.dll` check is impossible, because the assembly is split; instead, moved files and moved tests must be `R100` renames or unchanged test bodies. New tests: the boundary tests (a) to (h), the policy hook tests (3.1b) and the DI test 4.1, each with a mutation check.
- **Integration tests:** the `WebApplicationFactory<Program>` tests cover DI wiring (Phase 4) and the media and auth endpoints that use the moved gateways.
- **Proof of decision 5:** boundary test (a), the gateway csproj without `FrameworkReference`, and test 4.1, which builds the gateways in a bare `ServiceCollection` without a host.
- **Manual / homeserver tests:** login, dashboard, user page, room page and media preview against a Synapse test server after Phases 1 and 4; one Tuwunel login after Phase 4 if available; `docker compose -f docker-compose.build.yml build` after Phases 1 and 4.
- **Test data:** existing test doubles only; no real tokens or PII.
- **Mapping to acceptance criteria:** none (no SPEC change).

## 7. Rollout & Rollback

- **Deployment approach:** ordinary release after the final merge. The image gains one DLL. Nothing changes for operators: same environment variables, mounts and key ring.
- **Migration steps:** none. Cookies, keys and stored sessions stay valid, because `AesXmlDecryptor` and `MatrixClaimTypes` are untouched.
- **Rollback plan:** before the final merge, abandon or revert on the integration branch; `main` is untouched. After it, revert the merge commit (`git revert -m 1`).
- **Monitoring after release:** the startup log shows the destination policy line as before; no `FileNotFoundException` for `SynapseAdmin.Gateways` or `LibMatrix` in `docker logs`.

## 8. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| A moved file needs a Web SDK implicit using, and the fix gets made inside the file, breaking the 100% rename | `<Using>` items in the gateway csproj (step 1.4); check with `git diff -M --stat`. |
| The gateway's package versions differ from the app's shared framework, so the app builds against older or newer assemblies | Pin the versions the current .NET 10 shared framework ships (step 1.1); compare the app's `obj/project.assets.json` before and after. |
| Docker restore layer misses the new csproj | Step 1.5 and a local `docker compose … build`; CI's `docker-image.yml` builds the same Dockerfile on the phase PRs from Phase 1 on. |
| `LibMatrix` or `SynapseAdmin.Gateways.dll` missing from the published output after Phase 4 removes the direct references | Transitive project references copy them; check `dotnet publish` output and the container start after 4.3. |
| Removing `AddRoryLibMatrixServices` breaks a service someone resolves at run time | Nothing in `src/` resolves or injects a `LibMatrix` service (checked 2026-12-01); the `WebApplicationFactory` tests and the smoke run in 4.3 confirm it. |
| A split test changes or gets lost in Phase 2 | Same test names and bodies; compare the list of fully qualified test names across both projects before and after (`dotnet test --list-tests`). |
| Tests bound to private names break at run time | No private member is renamed in Phases 1 to 4; Phase 2 moves tests, not members, and searches `tests/` for moved names first. |
| Shared namespaces across assemblies confuse readers ("where is `SynapseAdmin.Models`?") | ADR 0007 and the AGENTS.md tree say which assembly holds what; a namespace rename stays a separate pass (B′). |
| `main` changes while the branch is open | The owner keeps `main` unchanged until the final merge. If it changes anyway, merge `main` into the integration branch (never rebase) and move any new file in an old gateway folder with `git mv`; boundary test (e) catches a missed one from Phase 3 on. |
| The CI trigger for the integration branch stays behind in `main` | Step F.1 removes it before the final PR; the comment next to it names the step. |
| CodeQL doesn't run on phase PRs | It runs on the final PR into `main`; a finding there is fixed on the integration branch. |
| Step 4.5 stops `LibMatrix.dll` or `ArcaneLibs.dll` from reaching the app's output or the published image, so the app fails at start | Its verification checks `dotnet publish`, the Docker image and a login; if the chosen option drops a DLL, take the other one or fall back to test (g) alone. |
| A `LibMatrix` exception still reaches the app at run time: the gateway translates only the errors a caller must tell apart (AGENTS.md "N-Tier Separation"), so other failures arrive as `MatrixException` or `LibMatrixException` in `RunGatewayCallAsync`'s general catch and in the logs | Nothing in the app names or inspects them (checked 2026-12-01), and test (g) and step 4.5 keep it so. Wrapping every `LibMatrix` exception is a deferred follow-up (§9). |
| A console consumer resolves the scoped `MatrixAuthGateway` from the root provider | Works without scope validation; documented on `AddMatrixGateways`. Changing the lifetime is out of scope (no consumer). |

## 9. Open Questions

Decided on 2026-12-01: same repository, namespaces kept (B), the five decisions of §1, an integration branch without an issue, CI for it from Phase 1 on (step 1.0) and removed in F.1, the AGENTS.md integration-branch rule in step 1.0, the policy implementation stays in the app, a separate gateway test project, no ASP.NET Core in the gateway project, Phase 4 is part of the work, the gateway project's three NuGet `PackageReference`s (`Microsoft.Extensions.Caching.Memory`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`) plus the test projects' packages at the versions `SynapseAdmin.Tests` already uses, and `MediaRangeForwardingTests` gets its gateway through the public `MatrixAuthGateway`, so `InternalsVisibleTo SynapseAdmin.Tests` goes (steps 2.5, 2.6, test (d2)), and only the gateway knows `LibMatrix` and `ArcaneLibs` (decision 4: tests (g), (h), step 4.5). `LibMatrix` exceptions that reach the app at run time without being named there are within decision 4 for this work.

No open questions.

**Deferred** (not part of this work):

- Wrapping every `LibMatrix` exception. The gateway translates only the errors a caller must tell apart, so other failures still reach `RunGatewayCallAsync`'s general catch and the logs as `MatrixException` or `LibMatrixException`. A follow-up would wrap them in exceptions of the gateway's own, which changes what the logs show.
- Naming of the gateway's DTOs. They are named `SynapseAdmin…` and live in `SynapseAdmin.Models.Requests` / `.Responses`. A name of their own (a gateway prefix or namespace) would mark them as the gateway's types and end the 16 name overlaps with `LibMatrix`. It renames about 60 types and touches every service and many tests, so it would be a separate mechanical pass, together with the namespace rename B′ if that ever happens.

## 10. Progress Notes

| Date | Note |
|---|---|
| 2026-11-28 | Plan drafted and paused. |
| 2026-12-01 | Reworked for the owner's decisions (§1). The plan PR changes nothing else; CI and the AGENTS.md rule come with Phase 1 (step 1.0). NuGet packages approved; `InternalsVisibleTo SynapseAdmin.Tests` goes. Decision 4 (only the gateway knows `LibMatrix`/`ArcaneLibs`) added with tests (g), (h) and step 4.5; DTO naming and wrapping `LibMatrix` exceptions deferred. After the test split, only `MediaRangeForwardingTests` would still need the gateway's internals (checked). Checked against `main` @ `cfb5115`: 78 files move (`HomeserverRateLimitedException` added by #619, `HomeserverDestinationPolicy` stays); the moved files and `LibMatrix`/`ArcaneLibs` use nothing from ASP.NET Core; nothing resolves the services `AddRoryLibMatrixServices` registers; the two largest gateway test files host Kestrel fake homeservers. |
| 2026-12-04 | Approved by the owner; [TODO.md](./TODO.md) filled from §5. |
| 2026-12-04 | Phase 1 on `ai/feature/gateway-project-phase-1`: no `<Using>` item was needed (step 1.4); the app resolves none of the gateway's three packages, because .NET 10 prunes them in favour of the shared framework, so the version risk in §8 doesn't arise. |
| 2026-12-04 | Phase 1 merged (#636) without the smoke login of step 1.8, which moves into step 4.3. Phase 2: `MediaRangeForwardingTests` has 12 tests, not 27 (step 2.5 miscounted). `LoopbackServer` moves to `SynapseAdmin.TestSupport` as well, since the discovery tests in both projects use it. The split tests keep names and bodies, but their class changes (`HomeserverDiscoveryClientTests`, `SynapseAdminGatewayUrlTests`, `MatrixAuthGatewayCacheTests`), so step 2.4 compares the test lists by method name. |
| 2026-12-04 | Phase 2 merged (#637). Phase 3: the boundary tests that fail against the old code are committed together with the change that makes them pass, so every commit stays green; the PR shows the earlier failures. 13 gateway DTO names overlap with `LibMatrix`, not 16 (step 3.4). Interface (d) also needed the two test policies to drop `HasAllowlist` and `Describe()`. |
| 2026-12-04 | Phase 3 merged (#639). Phase 4: step 4.5 takes `PrivateAssets="compile"` (the first option); `DisableTransitiveProjectReferences` isn't needed. It also hides `LibMatrix` from the gateway tests, which build SDK objects, so `SynapseAdmin.Gateways.Tests` references `LibMatrix` itself. The SDK's package IDs are `RoryLibMatrix` and `RoryLibMatrix.EventTypes`; in the app's `project.assets.json` all three SDK assemblies keep their runtime DLL and have no compile asset, and the published `deps.json` lists them as runtime-only references. Without `AddRoryLibMatrixServices`, the app no longer loads `LibMatrix` at startup, only at the first login, so the container start alone doesn't prove the DLLs load: the smoke login does. |
