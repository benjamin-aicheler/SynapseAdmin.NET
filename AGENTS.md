# AGENTS.md

## Project Overview

- **Purpose:** Self-hosted .NET 10 Blazor Server web app for administering Matrix Synapse (>= 1.145.0) and compatible homeservers (such as Tuwunel >= 1.8.2) via the Matrix Client-Server and Synapse Admin APIs, bundled with `LibMatrix` and `ArcaneLibs` git submodules and licensed under AGPL-3.0.
- **Primary users / consumers:** Matrix homeserver administrators only (not general Matrix end users).
- **Status:** Active Development (latest release `v1.19.2`) — auth, dashboard, user/room/media management, room recovery (make room admin, join a local user), room gallery, room history, event reports, event forensics, registration tokens, federation destinations, server notices, background updates, bulk media maintenance, localization (EN/DE/FR), Tuwunel >= 1.8.2 support, and MudBlazor themes are implemented (see [SPEC.md](./docs/SPEC.md)).
- **Owner / team:** Benjamin Aicheler

## Tech Stack

| Area | Technology | Version |
|---|---|---|
| Language | C# (Nullable enabled) | .NET 10 (`net10.0`) |
| Framework & UI | ASP.NET Core Blazor Server (Interactive Server) + MudBlazor | .NET 10 / MudBlazor `9.17.0` (`MudBlazor.Translations` `3.7.0`) |
| Projects | `SynapseAdmin` (web app, `Microsoft.NET.Sdk.Web`) and `SynapseAdmin.Gateways` (gateway class library, plain `Microsoft.NET.Sdk`, no ASP.NET Core) | — |
| Matrix SDKs | `LibMatrix` & `ArcaneLibs` (git submodules), referenced by `SynapseAdmin.Gateways` only | Branch `SynapseAdmin.NET` |
| Storage & State | No local DB (homeserver is source of truth); `ProtectedLocalStorage`, `IMemoryCache`, file keys (`./keys`), Serilog (`./logs`) | Serilog.AspNetCore `10.0.0` |
| Package Manager | NuGet (`.NET CLI`) + Git submodules | `.NET 10 SDK` |
| Testing | xUnit, bUnit, `Microsoft.AspNetCore.Mvc.Testing` | xUnit `2.9.3` / bUnit `2.16.3` |
| Static demo | Playwright for .NET (`demo/SynapseAdmin.Demo` only) | `1.66.1` |
| CI/CD | GitHub Actions (`.NET`, `Docker Image CI/CD` + `cosign`, `CodeQL`, `Demo Pages`) & Dependabot | — |
| Hosting / Runtime | Docker (`mcr.microsoft.com/dotnet/aspnet:10.0`, non-root `app` UID `1654`) & Docker Compose behind TLS reverse proxy | — |

## Setup & Commands

```bash
# Initialize submodules and restore NuGet dependencies
git submodule update --init --recursive
dotnet restore

# Start local development server (http://localhost:5235 / https://localhost:7256)
dotnet run --project src/SynapseAdmin/SynapseAdmin.csproj

# Build and run with Docker (local build vs pre-built GHCR image; the same image is on Docker Hub)
docker compose -f docker-compose.build.yml up --build
docker compose up -d

# Build & static type/nullability check (C# compiler)
dotnet build

# Run all unit, bUnit component, and integration tests (all test projects)
dotnet test

# Run a single test class or test method
dotnet test --filter "FullyQualifiedName~TestClassOrMethodName"

# Generate the static demo into an empty folder (--quick: one page of each kind); install-browser once before
dotnet run --project demo/SynapseAdmin.Demo -- install-browser
dotnet run --project demo/SynapseAdmin.Demo -- /tmp/demo-site --quick
```

**Prerequisites:** .NET 10 SDK (or Docker + Docker Compose); initialized git submodules (`LibMatrix/`). For Docker bind mounts (`./logs`, `./keys`), directories must be writable by UID `1654` (`chown -R 1654:1654 logs keys`), and `DP_PASSPHRASE` should be set in production.

## Project Structure

```text
/
├── SynapseAdmin.NET.slnx             # .NET 10 solution file
├── global.json                       # Pins a .NET 10 SDK (rollForward latestFeature)
├── src/SynapseAdmin.Gateways/        # Gateway class library: wire-level Matrix access (ARCHITECTURE.md ADR 0007; the app's folders under the namespace SynapseAdmin.Gateways, ADR 0008)
│   ├── Infrastructure/               # Gateways, factory, discovery client, AddMatrixGateways; Helpers/RoomSortKeys, Serialization/JsonStringConverter
│   ├── Interfaces/                   # IMatrixGateway, IMatrixAuthGateway, IHomeserverDiscoveryClient, IHomeserverDestinationPolicy
│   ├── Models/                       # Requests/, Responses/ (wire DTOs without a prefix, MediaDownload), the gateway's exceptions
│   └── Extensions/                   # LoggingExtensions (SanitizeForLogging)
├── src/SynapseAdmin/                 # Main Blazor Server + MVC web application
│   ├── Components/                   # Presentation layer (.razor + .razor.cs): App, Routes, ThemeSelector, LanguageSelector, RedirectToLogin, _Imports
│   │   ├── Pages/                    # Routed pages and their dialogs (*Dialog.razor)
│   │   ├── Layout/                   # MainLayout, NavMenu, ReconnectModal
│   │   └── Shared/                   # RoomGalleryGrid, UserDevicesPanel, UserConnectionsPanel, DialogPresets, MediaPreviewLauncher, StatusPoller
│   ├── Controllers/                  # HTTP endpoints: AuthController, MediaController (+ PartialMediaResult), CultureController
│   ├── Services/                     # Application layer: Matrix orchestration, session/auth, UI state
│   ├── Interfaces/                   # Contracts for every service
│   ├── Infrastructure/               # Security/ (HomeserverDestinationPolicy, client identity), DataProtection/, Themes/, Helpers/
│   ├── Models/                       # OperationResult, ViewModels/
│   ├── Extensions/                   # FormatExtensions, GatewayCallExtensions, SortDirectionExtensions, SnackbarExtensions, JsRuntimeExtensions, Mapping/
│   ├── Resources/                    # SharedResources*.resx (EN, DE, FR)
│   ├── wwwroot/js/                   # auth-bridge.js, gallery-interop.js, timezone-interop.js
│   ├── Properties/launchSettings.json # Local dev profiles (http://localhost:5235, https://localhost:7256)
│   ├── appsettings.json              # Serilog sinks and log retention
│   ├── Dockerfile                    # Multi-stage .NET 10 build running as non-root `app`
│   └── Program.cs                    # DI registration and ASP.NET Core middleware pipeline
├── demo/SynapseAdmin.Demo/           # Generates the static demo for GitHub Pages from the real app (ARCHITECTURE.md §7); not in the image
├── tests/SynapseAdmin.Demo.Tests/    # Tests of the demo generator without a browser
├── tests/SynapseAdmin.Tests/         # App tests: xUnit unit tests, bUnit tests (Components/), app test doubles (TestSupport/), WebApplicationFactory tests
├── tests/SynapseAdmin.Gateways.Tests/ # Gateway tests (never the app): characterization, probe, discovery, URL builders; Kestrel fake homeservers
├── tests/SynapseAdmin.TestSupport/   # Test doubles the app and gateway tests share: RecordingLogger, LoopbackServer
├── LibMatrix/                        # Matrix SDK + ArcaneLibs git submodules (DO NOT modify for app quirks)
├── reviews/                          # Timestamped code review reports
├── docs/                             # Project documentation (see Further Documentation)
│   ├── ARCHITECTURE.md               # System design, flows, risks
│   ├── SPEC.md                       # Living system specification
│   ├── TESTING.md                    # Test projects, test doubles, bUnit/MudBlazor traps
│   ├── LOCALIZATION.md, THEMING.md   # Adding languages and themes
│   ├── REFACTOR_RULES.md             # Behavior-preserving refactors
│   ├── CODEREVIEWTEMPLATE.md         # How to review code
│   ├── adr/                          # Architecture decisions (NNNN-title.md)
│   ├── reference/                    # Synapse Admin API (v1.167.0), Tuwunel status page (v2.0.0), homeserver behavior notes
│   ├── templates/                    # Generic document templates for starting other projects (*_TEMPLATE.md)
│   └── archive/                      # Completed refactor plans (YYYY-MM-refactor-plan.md)
├── PLAN.md, TODO.md                  # Plan and checklist of the active task
├── assets/                           # Explainer video (README embeds an uploaded copy)
├── docker-compose.yml                # Production GHCR compose config
├── DOCKERHUB.md                      # Docker Hub repository description (user-facing parts of README.md)
├── THIRD-PARTY-NOTICES.md            # Copyright notices and license texts of shipped third-party components (copied into the image)
├── docker-compose.build.yml          # Local source build compose config
├── .github/
│   ├── workflows/                    # dotnet.yml, docker-image.yml, codeql.yml, demo-pages.yml
│   └── dependabot.yml                # Weekly NuGet, Actions, Docker and DevContainer updates (not LibMatrix/)
├── .devcontainer/                    # VS Code dev container (.NET 10, Node 26, gh CLI, Claude Code, Codex CLI, Antigravity CLI)
├── .editorconfig                     # Formatting reference (see Code Conventions)
└── README.md                         # User & deployment documentation
```

For full system design, data flows, and component boundaries see [ARCHITECTURE.md](./docs/ARCHITECTURE.md).

## Code Conventions

- **N-Tier Separation:** Presentation (`.razor` / `.razor.cs`) handles UI state, interaction, and ViewModel display only. Application Services (`Services/`) handle business logic, Matrix orchestration, and ViewModel mapping. Gateways (`src/SynapseAdmin.Gateways`) handle all wire-level HTTP, URI encoding, and JSON concerns and return structured DTOs/nullable models—never raw `HttpResponseMessage` or protocol-leaking SDK objects. An error that a caller has to tell apart leaves the gateway as the gateway's own exception (`HomeserverNotAllowedException`, `HomeserverRateLimitedException`, `OperationNotSupportedByHomeserverException`), never as a `LibMatrix` exception, so no service names a `LibMatrix` type.
- **ViewModel Mapping:** Services turn gateway DTOs into ViewModels with extension methods in `Extensions/Mapping/` (one `<Area>MappingExtensions` class per area: `ToViewModel` / `ToViewModels` / `ToDetailViewModel`), not with object initializers inside the service (#435–#437). The mapper only copies fields; the service keeps its `OperationResult`, its null-result handling and page assembly (such as `UserMediaPageViewModel`'s offset and totals).
- **Static Demo:** A new `IMatrixGateway` member also needs an answer in `demo/SynapseAdmin.Demo/Data/DemoMatrixGateway` (writes throw). Never add a demo or sign-in switch to the app. After changing the layout, tabs or loading indicators, generate the demo with `--quick` (#740).
- **Interfaces & DI:** Extract an interface in `src/SynapseAdmin/Interfaces/` for every service, register it in `Program.cs`, and inject it with `[Inject]`. Components use `IMatrixAuthStateService` for the login state, never the concrete `MatrixAuthenticationStateProvider` (#451). Keep the `AuthenticationStateProvider` registration next to it: Blazor resolves the base type, and both names resolve to the same instance per circuit (`AuthStateProvider_IsOneMatrixProviderPerCircuitScope`).
- **Gateway Pattern & Capability Checks:** The boundary itself is described in [ARCHITECTURE.md](./docs/ARCHITECTURE.md) §3 (ADR 0007, 0008). Rules:
  - Services talk to Matrix only via `IMatrixGateway` (from `IMatrixSessionService`); unauthenticated login/discovery uses `IMatrixAuthGateway`. In Razor components, check `IMatrixGateway.SupportsAdminApi`, never a concrete gateway type (`is SynapseAdminGateway`).
  - Implement missing endpoints in `SynapseAdminGateway` with `ClientHttpClient`—never modify `LibMatrix/`. A new gateway class goes in the gateway project's `Infrastructure/`, a new interface member in its `Interfaces/`, a new wire DTO in `Models/Requests/` or `Models/Responses/`. No gateway type goes in an app namespace; the app's `Models/` holds only `OperationResult` and `ViewModels/`.
  - Name a wire DTO for what it holds, without a prefix (`RoomListResponse`, `StateEventResponse`). A response body ends in `Response`, never `Result` (which in the app means an operation's outcome). No DTO takes the name of a public `LibMatrix`, `ArcaneLibs` or app type, and a nested DTO doesn't repeat its outer type's name (`RoomListResponse.Room`).
  - Only the gateway project references `LibMatrix` (`PrivateAssets="compile"`), so `using LibMatrix;` doesn't build in the app or the app tests. Register the gateways with `AddMatrixGateways(policy)`. The concrete gateways and `JsonStringConverter` stay `internal`, and no public gateway type shows a `LibMatrix` or `ArcaneLibs` type. `GatewayAssemblyBoundaryTests`, `GatewayNamingTests` and `AppBoundaryTests` check all of this: when one fails, fix the code, not the test.
  - Reuse the request helpers: `MatrixGatewayBase.SendDeleteAsync` (see Always) and `SendDeleteAsync<TResponse>` for a DELETE whose JSON answer is read (an empty body returns `null`, #518); in `SynapseAdminGateway`, `GetWithCompatibilityOptionsAsync<T>` (see Known Pitfalls), `GetOptionalStatusAsync<T>` for a status read where `404`, `M_NOT_FOUND` or `M_UNRECOGNIZED` means "none" (#518), and `PostEmptyAsync(url, cancellationToken)` for a POST that sends `{}` and reads no body (#442). Call `ClientHttpClient` yourself instead of a `LibMatrix` method that takes no `CancellationToken`, as `MatrixGatewayBase` does for the Client-Server alias and directory calls (#580).
  - **URL encoding:** encode path segments and query values with `.UrlEncode()` (form encoding), opaque tokens such as `since` and `next_token` included (Synapse's public room `since` is base64 and can contain `+`). A room alias or a device ID in a path takes `Uri.EscapeDataString` instead: both may contain spaces, form encoding sends a space as `+`, and a path keeps `+`, so the request would name another alias or device (#580, #598).
  - Take each endpoint's HTTP method, and where each parameter goes (path, query or body), from the [Synapse Admin API reference](./docs/reference/synapse-admin-api-v1.167.0.md) or the [Matrix Client-Server spec](https://spec.matrix.org/latest/client-server-api/), never from `LibMatrix`: it sends `PUT` for the quarantine endpoints (Synapse: `POST` only, #516), `POST` for room directory visibility (spec: `PUT`, #517), and the shadow login's `valid_until_ms` as a query parameter, which Synapse ignores (#539).
- **Synapse Admin API as the Contract:** The UI offers only operations Synapse supports and describes them as the [reference](./docs/reference/synapse-admin-api-v1.167.0.md) does, in the same words for every homeserver: no labels, hints or options per server ([ARCHITECTURE.md](./docs/ARCHITECTURE.md) ADR 0006, SPEC.md §3). Services may combine endpoints but never change for a server: nothing outside the gateway's `Infrastructure/` compares `ServerBrand` (`AppBoundaryTests`; the dashboard only displays it). A server's gateway corrects its deviation so the result matches Synapse's (#541), or throws `OperationNotSupportedByHomeserverException` before sending anything; never a plain `NotSupportedException`, which the service layer treats as an ordinary failure. Record each accepted difference in SPEC.md §10. A server with known deviations gets its own gateway class derived from `SynapseAdminGateway` that overrides only the deviating methods (`TuwunelAdminGateway`); `MatrixAuthGateway` picks the class after the probe, and no gateway method checks the brand. Make a private request helper `protected` when an override needs it; a request only one server's override needs stays in that class, such as `TuwunelAdminGateway`'s read of a registration token before an update (#548). Find a server's deviations in its handler source and record them in [docs/reference/homeserver-behavior.md](./docs/reference/homeserver-behavior.md): Tuwunel's [status page](./docs/reference/tuwunel-admin-api-v2.0.0.md) only says which endpoints it serves. Don't add per-operation server version checks yet (SPEC.md §14).
- **Blazor & MudBlazor UI:** Use standard .NET 10 idiomatic C# and MudBlazor components (not raw Bootstrap) focused on data density. Always use code-behind (`.razor` + `.razor.cs`) with no inline `@code` blocks, and bind strictly to `Models/ViewModels/`—never pass raw SDK models to the UI.
- **Razor Markup Hygiene:**
  - Comment markup with Razor comments (`@* … *@`), never HTML comments, which the compiler strips anyway (#424).
  - Don't repeat in a component what `Components/_Imports.razor` provides (`@inject IStringLocalizer<SharedResources> L` and its `@using` directives, #414, #429). It applies to markup only: `.razor.cs` can use `L` but needs its own `using` directives.
  - The compiler drops the whitespace between an element and an `@if` block on the next line, so text in the block renders glued to it ("Blocked:No", #586): use components with their own spacing (chips), or keep the text on the element's line.
  - An event handler renders only after its first `await` and when it ends: state set later, before awaiting a long operation (a progress line, a Stop button), needs `StateHasChanged()` (`UserDetails.DeleteAllMedia`, #599).
  - A `MudTable` `ServerData` callback checks its `token` after each `await` and returns an empty `TableData` if it is cancelled, before it sets page state or shows a snackbar: MudTable cancels a load that a newer one replaces (`SupersededListLoadTests`, #624).
- **Error Handling & Silent Cancellation:** Service methods return `OperationResult` or `OperationResult<T>`. Run each gateway call through `sessionService.RunGatewayCallAsync(L, failureKey, logFailure, call)` instead of writing the try/catch ladder by hand (#482–#488); what it returns for each case is in [ARCHITECTURE.md](./docs/ARCHITECTURE.md) §8. Put checks that must run after the session check, and the method's null-result rule, inside `call`. A read that a page runs by itself passes `logRefusal`, so a homeserver's refusal is logged at `Debug`. `MatrixSessionService` keeps its own catches (login and session semantics). Components report results through `Snackbar.ShowResult(result)` / `ShowFailure(result)`, which skip `Severity.Normal` and return whether they showed one; never compare with `Severity.Normal` by hand, use `OperationResult.IsSilent` for a result shown outside a snackbar (#588). `Login` redirects or shows an inline alert instead. Never pass `ex.Message` or stack traces to `OperationResult.Failure`: log details server-side and return localized strings.
- **Null Gateway Results:** When a gateway call returns `null`, collection reads (lists, directories, aliases, memberships) return `OperationResult.Ok` with an empty collection; single-resource reads ("not found") and operations return `OperationResult.Failure` (#395). The room deletion status is the exception (`RoomDeletionState.Unknown`, ARCHITECTURE.md §5).
- **Login Failures:** A failed password or token login never clears an existing session: `MatrixSessionService` replaces `Gateway` only after the new credentials are verified. Only `RestoreSessionAsync`, which replaces the session by design, clears `Gateway` on failure (#395).
- **Logging:** Inject `ILogger<T>`, log exceptions/errors for traceability, and sanitize untrusted strings with `.SanitizeForLogging()`. Never swallow an exception silently: a recovering catch logs at `Debug` for expected failures (a denied clipboard write, a lost circuit) and at `Warning` for developer errors such as a theme that can't be created (O-01). Never log clipboard text, access tokens, raw event JSON, message contents or a redaction reason.
- **Localization (`EN`, `DE`, `FR`):** Services localize **Business Outcomes** via `IStringLocalizer<SharedResources>`; `.razor.cs` injects `IStringLocalizer` only for **Interaction Logic** (dialog titles/messages, UI-only alerts, dynamic page titles), never service-level business text; `.razor` uses `IStringLocalizer` for **Static Layout** strings. See [LOCALIZATION.md](./docs/LOCALIZATION.md).
- **Detail Pages & Destructive Actions:** Blazor reuses routed detail pages (`RoomDetails`, `UserDetails`, `RoomGallery`, and `EventForensics` for its `eventId` query, #521) when only the route parameter or query changes. On parameter change, clear the old model, cancel the previous `CancellationTokenSource`, and discard late responses before the first `await`. Capture the *currently displayed* entity ID before confirmation (never read the route parameter), include it in the confirmation prompt, and re-verify it is still displayed afterward; otherwise abort with `SelectionChangedActionAborted`.
- **Timezone & Themes:** Convert/interpret user-facing timestamps via `ITimeZoneService` (initialized through JS interop in `MainLayout`), never `DateTime.Now` or `TimeZoneInfo.Local`. Add themes by implementing `IAppTheme` in `src/SynapseAdmin/Infrastructure/Themes/` ([THEMING.md](./docs/THEMING.md)).
- **Shared Helpers:** Reuse these instead of writing another copy (#460–#469, #482, #491); their XML doc comments say how:
  - `GatewayCallExtensions.RunGatewayCallAsync`, `SnackbarExtensions.ShowResult` / `ShowFailure` (see Error Handling).
  - `MatrixIdHelper`: `IsOnServer` (case-insensitive, for links and lookups), `IsUserId`, `IsLocalUserId` (exact server name, for anything the homeserver checks as local, #587), `IsRoomId` (both room ID forms, no alias), `IsRoomAlias`, `IsServerName`.
  - `MediaHelper.IsImage` / `IsVideo` / `IsAudio(mediaType, comparison)`: each caller passes its `StringComparison`, because the media tables, the gallery and the preview sandbox deliberately differ.
  - `SortDirection.ToSynapseDir(whenUnsorted:)`: `"f"` for rooms and users, `"b"` for event reports.
  - `StatusPoller<TStatus>` to follow a long-running homeserver operation, with the page's own constants and constant log templates (#535, #600).
  - `DialogPresets.Small()` / `Medium()` / `SmallWithCloseButton()` / `MediumWithCloseButton()` (dialog options, a new instance per call), `MediaPreviewLauncher` (preview URL and dialog), `JsRuntimeExtensions.TryCopyToClipboardAsync(text, Logger)` (each caller keeps its own messages), `FormatExtensions.FormatSize()` for every displayed byte size, `RoomMediaItemViewModel.CopyMetadataFrom` and `RoomMappingExtensions.ApplyMetadata` (`MediaId` is never copied), `GatewayConstants` (brand and version sentinels, the server-version path), `MatrixClaimTypes`.
  - `UserDeviceService.IncludesOwnSessionDevice(gateway, userId, deviceIds)` before any operation that signs devices out: the session's device is `IMatrixGateway.DeviceId` (the `/whoami` answer), and if it is `null`, every device of the signed-in admin counts as it (SPEC.md AC-23, #598).
  - Never change a `MatrixClaimTypes` value: issued cookies contain them. `MatrixAuthenticationStateProvider.CreateAuthenticatedState(gateway)` (authentication type `"MatrixAuth"`, #438) and `AuthController.SignIn` build the four session claims in the same order; change both together.
  - `RoomAliasesDialog` validates the alias server name ordinally and case-sensitively, so it doesn't use `MatrixIdHelper`.
- **Testing Expectations:** Changed logic gets tests; [TESTING.md](./docs/TESTING.md) says where they go and how to write them. Each mapper gets a property-by-property `MappingExtensionsTests` test, each changed service method a row in its `*ServiceCharacterizationTests.cs`, each gateway request a wire-level test in `tests/SynapseAdmin.Gateways.Tests`. bUnit tests extend `DetailPageTestBase`, implement `IAsyncLifetime` when deriving from `BunitContext`, stay culture-independent (strings through `IStringLocalizer`, never hard-coded English), and never pass a wait timeout below the 10 s default. Reuse the test doubles listed in TESTING.md §2 instead of writing new ones. Read TESTING.md §3 before writing a component test: MudBlazor and bUnit have many traps.
- **Tests Bound to Private Names:** More than 20 test files reach private component members by name (`InvokeHandler(cut, "Name", …)`, `GetField<T>`, `GetMethod`), so a rename still compiles but fails at run time. Before you rename or remove a private member of a component, search `tests/` for its name in quotes; if its logic moves, keep the member as a thin wrapper. Keep the literal values tests pass, such as the gallery filters `"all"`, `"local"`, `"remote"` and `"file"`.
- **Formatting:** The repo-root `.editorconfig` is the reference: LF, UTF-8, 4-space indent for C#/Razor/JS/CSS, 2-space for JSON/YAML/XML/project files, braces on their own line, trimmed trailing whitespace, final newline. IDE0005, IDE0055, IDE0036, IDE0040 and IDE0044 show in the editor only; CA1805 and CA1869 also in the build, as warnings. Keep our projects at 0 warnings for these rules; check the IDE rules with the A1 audit of the [archived refactor plan](./docs/archive/2026-11-refactor-plan.md) (§1.2, §1.3). CA1508 stays off: its findings (`BackgroundUpdates`, `UserDetails`) are deliberate re-checks after an `await`. `LibMatrix/` keeps its own `.editorconfig`.
- **Tuning Values:** Timeouts, cache lifetimes, rate limits, cookie lifetimes and similar limits are named constants in the class that uses them, not configuration. An environment variable or appsettings key for one is a feature and needs a SPEC.md entry first (#396).
- **Licensing:** All contributions must comply with AGPL-3.0. When a NuGet package or submodule that ships with the app (in the `dotnet publish` output) is added or removed, update [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md) in the same PR: MIT needs the copyright notice, Apache-2.0 the license text and any NOTICE file. The Dockerfile copies it and `LICENSE` into `/app`, and `.dockerignore` excludes every other `*.md`, so keep its name. The About page links to it instead of repeating it, and `AboutPageTests` checks those links (#709).

## Workflow

We strictly follow **GitHub Flow** (direct commits to `main` are prohibited):

- **Before starting:** Sync `main` (`git checkout main && git pull origin main`). Read [SPEC.md](./docs/SPEC.md), [ARCHITECTURE.md](./docs/ARCHITECTURE.md), and if an active task is in progress, [PLAN.md](./PLAN.md) / [TODO.md](./TODO.md).
- **Feature Lifecycle (`SPEC → PLAN → TODO`):** [SPEC.md](./docs/SPEC.md) is the living system specification—extend it for new features first (tag new additions `[Planned]` until implemented). For non-trivial changes, fill single-task [PLAN.md](./PLAN.md) (`Draft` → `Approved`), then populate [TODO.md](./TODO.md) and execute one task at a time (ignore `PLAN.md` / `TODO.md` unless `PLAN.md` is active in `Approved` or `In Progress`). When finished (before PR merge or when starting the next task), finalize `[Planned]` updates in [SPEC.md](./docs/SPEC.md) (and [ARCHITECTURE.md](./docs/ARCHITECTURE.md) if structure/flows changed) and clear/reset [PLAN.md](./PLAN.md) and [TODO.md](./TODO.md) back to their blank templates.
- **Where Documentation Goes:** Write each fact in one place and link to it from the others:
  - **Before recording a lesson,** check that it is:
    - durable and project-wide, not about the current task (that goes in PLAN.md / TODO.md);
    - not already enforced by a test, an analyzer or the code's own doc comments;
    - not already written down: search `docs/` and AGENTS.md first, and extend or link instead of repeating.

    Record it in the same PR as the change that taught it. A rule the user didn't state or confirm is proposed in the PR description, not added on its own.
  - **AGENTS.md:** rules for working on the code (conventions, boundaries, pitfalls), each as a short rule or a trigger ("before changing X, read Y"), at most a few lines. It follows [docs/templates/AGENTS_TEMPLATE.md](./docs/templates/AGENTS_TEMPLATE.md) and stays concise. When you learn a new lesson, add the rule here and its explanation to the file below where it belongs.
  - **[SPEC.md](./docs/SPEC.md):** what the app does: requirements, acceptance criteria, edge cases written as behavior (§10, including each difference between servers the app refuses or accepts), product and feature risks, decisions. It follows [docs/templates/SPEC_TEMPLATE.md](./docs/templates/SPEC_TEMPLATE.md): the what and why, not class or method names.
  - **[docs/reference/homeserver-behavior.md](./docs/reference/homeserver-behavior.md):** what Synapse and Tuwunel actually do with an endpoint, found in their source (versions, handlers, reasoning). The SPEC.md §10 entry says what the app does about it and links there.
  - **[ARCHITECTURE.md](./docs/ARCHITECTURE.md):** how the system works: components, layering, flows, technical and operational risks (§10). It follows [docs/templates/ARCHITECTURE_TEMPLATE.md](./docs/templates/ARCHITECTURE_TEMPLATE.md): the stable big picture, not implementation details, which go in code comments. Each architecture decision gets a file in [docs/adr/](./docs/adr/) (`NNNN-title.md`: context, decision, alternatives, consequences) and one row in ARCHITECTURE.md §9.
  - **[TESTING.md](./docs/TESTING.md):** how to test: test projects, doubles, bUnit and MudBlazor behavior.
  - **[docs/templates/](./docs/templates/):** generic templates for starting other projects. Keep them free of anything specific to this one (issue numbers, class names, .NET commands).
  - **[DOCKERHUB.md](./DOCKERHUB.md)** is the exception: the Docker Hub repository description, which `docker-image.yml` uploads on every push to `main`. It repeats README.md's sections for people who run the image (supported versions, features, homeserver compatibility, security, running the container, reverse proxy, replicas) without GHCR or development content. When you change one of those sections, change DOCKERHUB.md the same way. Docker Hub renders neither GitHub alerts (`> [!NOTE]`) nor relative links, so write alerts as bold blockquotes and links as absolute GitHub URLs there, and keep the file under Docker Hub's 25,000-byte limit.
- **Behavior-Preserving Refactors:** For a change that must not alter behavior, follow [REFACTOR_RULES.md](./docs/REFACTOR_RULES.md), whether or not it is a task in a refactor plan. Commit characterization tests for code without tests before the production change, in the same PR. Keep mechanical and structural changes in separate passes. A pure constant extraction is checked by a byte-identical `SynapseAdmin.dll` instead (Phase 3 intro of the [archived refactor plan](./docs/archive/2026-11-refactor-plan.md)). The audit-only analyzer builds A1 (style) and A2 (quality) in its §1.2 measure warnings that the normal build doesn't report. An active refactor plan lives at the repo root as `REFACTOR_PLAN.md`. When all its tasks are merged, `git mv` it to `docs/archive/YYYY-MM-refactor-plan.md`, add an "Archived" line with the date and the last PR at the top, and fix its relative links (`../../`).
- **Branching:** Create a dedicated branch per task (`ai/feature/issue-<number>-<description>` or `ai/bugfix/issue-<number>-<description>`, omitting `issue-<number>-` if no issue is linked). If no GitHub issue number was provided, ask the user whether to provide one or create one (optional if declined).
- **Commits:** Use [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `refactor:`). Keep commits atomic and link issues (`Closes #42`, `Fixes #42`).
- **Integration Branches:** A large change that has to reach `main` as a whole may use a temporary integration branch `feature/<name>`, with one PR per phase into it from a branch `ai/feature/<name>-<phase>`. While it exists, its name is in the `pull_request` branches of `.github/workflows/dotnet.yml` and `docker-image.yml`, so every phase PR runs CI (CodeQL stays on `main`). Merge `main` into it when `main` changes, never rebase it. Take it into `main` with a merge commit (no squash), after removing it from those triggers, so the phase PRs stay in the history.
- **Required Checks:** The `main` ruleset requires the jobs `build`, `build-and-push` and the three `Analyze (…)` jobs by name ([ARCHITECTURE.md](./docs/ARCHITECTURE.md) §7). Before you rename or remove one of them, or stop a workflow from running on PRs into `main` (path filters, triggers), ask the user to change the ruleset to match; otherwise every PR waits for a check that never comes.
- **Pre-push verification & PRs:** Run `dotnet build` and `dotnet test` locally and verify both pass before pushing (`git push -u origin <branch-name>`). Skip both when the commits change only Markdown files (`*.md`): no build, test or CI step reads them. Open a PR against `main` (`gh pr create`) referencing the issue (`Resolves #42`). Resolve conflicts locally and delete the local branch after merge. To change a PR description afterwards, use `gh api -X PATCH repos/benjamin-aicheler/SynapseAdmin.NET/pulls/<n> -F body=@<file>`: `gh pr edit` currently fails with a GitHub Projects (classic) deprecation error. `gh issue view` fails the same way, so read an issue with `gh api repos/benjamin-aicheler/SynapseAdmin.NET/issues/<n>` and its comments with `…/issues/<n>/comments`.
- **Automated Code Review:** When reviewing code, follow [CODEREVIEWTEMPLATE.md](./docs/CODEREVIEWTEMPLATE.md): it defines the severities and the finding format, and it checks Security, Bugs, Performance, Architecture, Error Handling and Tests & Documentation against this file. Save the report to `reviews/YYYY-MM-DD_HH-MM-SS_review.md`, summarize Action Items in chat, and ask before implementing High/Medium fixes.
- **.NET Version Policy:** The app stays on .NET 10. Keep the floating .NET 10 versions (Dockerfile tags, `setup-dotnet`, devcontainer feature), `global.json` (CI runners also have newer SDKs, which `dotnet` would otherwise pick) and Dependabot's "Stay on .NET 10" rules; moving to a new .NET version is a deliberate change ([ARCHITECTURE.md](./docs/ARCHITECTURE.md) §7).
- **Server Version Minimums:** A new endpoint or parameter that an older Synapse lacks raises the Synapse minimum (`IsSynapseAdminCapable`, SPEC.md AC-29; which release added what is in [docs/reference/homeserver-behavior.md](./docs/reference/homeserver-behavior.md#synapse-versions-612)). Find the first release that serves it in Synapse's source (its release tags), not only in the reference's "Added in" notes, which most endpoints lack. A raised Synapse or Tuwunel minimum adds a row to README.md's "Supported Versions" table (and DOCKERHUB.md's) for the first app release that enforces it, and the row above it ends with the previous release.

## Boundaries

### ✅ Always
- Extract an interface in `Interfaces/` for every new service and return `OperationResult` / `OperationResult<T>`.
- Propagate `CancellationToken` through services and gateways. For a raw HTTP `DELETE`, call `MatrixGatewayBase.SendDeleteAsync(url, content, cancellationToken)`, which instantiates `HttpRequestMessage(HttpMethod.Delete, url)` and calls `ClientHttpClient.SendAsync(reqMessage, cancellationToken)`, because `LibMatrix`'s `DeleteAsync`/`DeleteAsJsonAsync` lack token overloads (#440).
- Dispose `MediaDownload` (owns the `HttpResponseMessage`).
- Run `dotnet build` and `dotnet test` before pushing commits, unless they change only Markdown files.
- Pin each action in `.github/workflows/` to a full commit SHA with its version as a comment (`uses: docker/login-action@<sha> # v4.8.0`): the repository rejects tags ([ARCHITECTURE.md](./docs/ARCHITECTURE.md) §7). Take the SHA of the release tag (`gh api repos/<owner>/<action>/commits/<tag> --jq .sha`). Give every job `timeout-minutes` and every `actions/checkout` `persist-credentials: false` (§7).

### ⚠️ Ask first
- Before creating a new GitHub issue when none was provided, or before implementing High/Medium fixes after generating a code review report.
- Before adding NuGet dependencies, modifying `.github/workflows/`, changing Docker security settings, or updating the `LibMatrix/` submodule.

### 🚫 Never
- Commit or push directly to `main`, or run `git push --force` on shared branches.
- Commit secrets, credentials, access tokens, `DP_PASSPHRASE` production values, or real user PII.
- Modify the `LibMatrix/` submodule to work around Synapse Admin API gaps or quirks.
- Put bridge keys or tokens in URLs/query strings, or reintroduce a GET sign-in endpoint.
- Expose raw `ex.Message`, stack traces, or `HomeserverNotAllowedException` text to the UI.
- Read `IHttpContextAccessor` directly for client IP inside Blazor circuit handlers, or use per-circuit random rate-limit keys.
- Use `LibMatrix`'s `HomeserverResolverService`/`HomeserverProviderService` or `hsProvider.GetAuthenticatedWithToken`/`Login`/`GetRemoteHomeserver` on the auth path, or `GetMediaStreamAsync`/`GetMediaUrlAsync` for media downloads (no token/range; triggers an extra undisposed probe `GET` per request).
- Synthesize HTTP `206` locally from a non-seekable stream, or reintroduce `max-age` on protected media.
- Use `DateTime.Now`/`TimeZoneInfo.Local`, inline `@code` blocks, concrete gateway type checks in UI, or hard-coded English strings in bUnit tests.

## Security & Data Protection

[ARCHITECTURE.md](./docs/ARCHITECTURE.md) describes how these mechanisms work: the login, cookie bridge and media flows in §5, data at rest in §4, configuration in §7, the destination policy and client IP handling in §8, and known limitations in §10. When you change them, keep these rules:

- **Cookie Bridge:** Start the handoff only through `IAuthCookieService` (`Login` and `NavMenu` use it). Bridge keys stay single-use, expire after 60 seconds, stay bound to the circuit's antiforgery token and travel only in the `POST /Auth/SignIn` body. Claim a key atomically (`Interlocked`), and reject a mismatched binding **without burning the key**.
- **Data Protection at Rest:** The key ring in `./keys` is encrypted with `DP_PASSPHRASE`. Renaming or moving `AesXmlDecryptor` makes the existing keys unreadable (see Dynamically Wired Code).
- **Rate Limiting & Client IP:** Throttle password logins per IP *and* per cross-IP `(homeserver, account)`, and token logins **per IP only** (#368). Never reintroduce a homeserver-only bucket. The homeserver's own rate limit on a password or token login (HTTP `429` or `M_LIMIT_EXCEEDED`) reaches `MatrixSessionService` as `HomeserverRateLimitedException`, which it reports as `TooManyLoginAttempts`: `HomeserverDiscoveryClient` throws it for the login request, and `MatrixAuthGateway` translates the SDK's or the HTTP stack's exception while it sets up a session from a token. Keep the separate `"auth"` rate limiter on `POST /Auth/SignIn`. Get the client IP only through `IClientIdentityProvider`; a missing IP goes to the shared `"unknown"` bucket with a warning.
- **SSRF / Cleartext Policy:** Send every unauthenticated discovery and login request through `HomeserverDiscoveryClient`, so that `IHomeserverDestinationPolicy` checks the entry host, every `.well-known` hop, every redirect and the resolved socket IP. The policy is the app's (`HomeserverDestinationPolicy`): the gateway has none of its own and only calls the interface's three checks (`EnsureEntryAllowed`, `EnsureHopAllowed`, `IsAddressAllowed`; `DestinationPolicyHookTests`). Startup logging uses the concrete class's `Describe()` and `HasAllowlist`. A non-empty `HOMESERVER_ALLOWLIST` stays a hard gate that fails closed. Show `HomeserverNotAllowedException` only as the localized `HomeserverNotAllowed` message. Calls after login are not re-checked at connect time (ARCHITECTURE.md §10), so don't rely on the policy there.
- **Media Streaming (`MediaController`):** `Download`, `Preview` and `Avatar` authorize, restore the session and open the media (`IMatrixGateway.OpenMediaAsync`, `ResponseHeadersRead`) **before** they evaluate `If-None-Match`, including `*` and `Range` requests (#370). Missing or quarantined media returns `404`, never `304`, and a `304` disposes the unread stream. Forward only a single `bytes` range, and only if an `If-Range` validator, when present, matches strongly (#372). Relay the homeserver's `206` (through `PartialMediaResult`), its `416`, or its full `200`. Fall back to `/_matrix/media/v3/download` only on `M_UNRECOGNIZED` or a bare `404`/`405`, never on `M_NOT_FOUND`. Keep `Cache-Control: private, no-cache` on protected media, so deletion, quarantine or revocation takes effect at once. `Download` and `Preview` set `X-Content-Type-Options: nosniff` themselves, in addition to the global middleware. This is deliberate defense in depth for user-uploaded content (#396), so don't remove it as a duplicate.

## Known Pitfalls

### SDK and wire level

- **`GetFromJsonAsync` Option Mutation:** `LibMatrix`'s `MatrixHttpClient` mutates the `JsonSerializerOptions` passed to `GetFromJsonAsync` and always adds converters that read `float`, `double` and `decimal` only from JSON strings. For endpoints with inconsistent types (a numeric or string `next_token`) or with JSON numbers of those types, call `SynapseAdminGateway.GetWithCompatibilityOptionsAsync<T>(url, cancellationToken)` (`SynapseCompatibilityJsonOptions`, `JsonStringConverter`, #439); the background updates status failed while an update ran (#691). Keep every `JsonSerializerOptions` in a `static readonly` field, as `SynapseCompatibilityJsonOptions` and `EventForensicsService.IndentedJson` do (CA1869, #430).
- **`MatrixHttpClient` Omits Null Properties:** `ClientHttpClient.PostAsJsonAsync`/`PutAsJsonAsync` always set `DefaultIgnoreCondition = WhenWritingNull`. Where Synapse treats an explicit `null` differently from an omitted field, mark the property `[JsonIgnore(Condition = JsonIgnoreCondition.Never)]` and assert the exact body in a wire-level test (`RegistrationTokenUpdateRequest`, #519). A body serialized with `JsonSerializer.Serialize` for `SendDeleteAsync` writes every `null`: mark optional fields `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (`RoomDeleteRequest`, #543).
- **`MatrixHttpClient` Error Responses:** `ClientHttpClient.GetAsync`/`SendAsync` throw on a non-success response before the caller's own `EnsureSuccessStatusCode` runs: `MatrixException` for a Matrix JSON error body (`M_LIMIT_EXCEEDED` is retried after a delay), `HttpRequestException` for any other body; a `502` with a non-JSON body is retried, then fails with `InvalidDataException`. Only `SendUnhandledAsync` returns the raw response (`OpenMediaAsync`). Keep the gateways' `EnsureSuccessStatusCode` calls as a defensive fallback (#439).
- **Probe Cancellation:** Every catch in the capability probe is `catch (Exception) when (!cancellationToken.IsCancellationRequested)`, so a cancelled probe propagates instead of caching a gateway without the admin API (ARCHITECTURE.md §5).

### Synapse and Tuwunel behavior

What each endpoint does on Synapse and Tuwunel is in SPEC.md (the AC named below and §10). Read it before changing the code of that area; these are the rules that code must keep.

- **Timestamp Units:** `creation_ts` is in **milliseconds** on `/_synapse/admin/v3/users` (`FromUnixTimeMilliseconds` in `UserMappingExtensions.ToViewModel`) and in **seconds** on `/_synapse/admin/v2/users/{userId}` (`FromUnixTimeSeconds` in `ToDetailViewModel`). **Do not unify or alter these two conversions.** Room admin responses use `avatar`, user and CS responses `avatar_url` (SPEC.md AC-9).
- **Room List Sorting:** Sort only by documented `order_by` keys, never `alphabetical`. `RoomService` reverses `dir` for the keys Synapse sorts largest first, and `TuwunelAdminGateway` reverses it again; both use `RoomSortKeys`. `size` is the member count; database size comes from `statistics/database/rooms`, whose names `RoomService` caches (SPEC.md AC-13, §10).
- **Room Gallery Metadata:** Filters need a metadata lookup per item. Don't filter on `MediaType` or `UploadName` without checking `_loadedMetadataMxcs`; only `null` means "no metadata"; a `[JSInvokable]` method calls `StateHasChanged()` itself (ARCHITECTURE.md §5 "Room Gallery Metadata Lookups", SPEC.md AC-10).
- **Room Media Duplicates:** `/_synapse/admin/v1/room/{roomId}/media` lists an MXC URI once per event reference. Compare whole MXC URIs ordinally, and never key a dictionary on its raw URIs without deduplicating first (SPEC.md AC-6).
- **Per-Homeserver Cache Keys:** `IMemoryCache` is shared by every session in the process, and sessions can be on different homeservers. A cache key for homeserver data includes the homeserver: `RoomService` builds `<prefix>:{HomeserverCacheScope}:{id}` (the homeserver URL without a trailing slash, in lower case, #431). Scope new caches the same way.
- **Long-Running Operations:** Room deletion, history purge and user redaction only start a background task and return an ID (ARCHITECTURE.md §5). Never show a deletion's, a purge's or a redaction's `error` text in the UI; `RoomService` and `UserRedactionService` log it. An unknown status is `…State.Unknown`, not a failed check (SPEC.md AC-11, AC-25).
- **Creating a User Modifies an Existing One:** `PUT /_synapse/admin/v2/users/{userId}` creates the user or modifies an existing one. `UserService.CreateUserAsync` sends it only when `GetUserDetailsAsync` returns `null`, which the gateway returns for `M_NOT_FOUND` only (`M_UNRECOGNIZED`, a bare `404` and other errors throw); keep this check in front of any new caller that means to create. Edits need the opposite check (`EditExistingUserAsync`) and carry only the edited fields: never send `admin` from an edit that doesn't change it (SPEC.md §10 "Partial account edits", #584).
- **Paging:** The numbered tables (users, event reports, user media) send `from = page × pageSize` as an item offset; Synapse and Tuwunel implement `from` as an offset (`ListPageOffsetTests`). A list read whole follows `next_token` (SPEC.md AC-4, AC-16, §15).
- **Bulk Media Operations:** Bulk local media deletion and deleting all of a user's media have different rules (protected, quarantined and avatar media; `from=0` on every call; the final list read). Read SPEC.md AC-15, AC-24 and §10 before changing either.
- **Redacting a User's Events:** Always send `rooms` (an empty list means the user's joined and banned rooms, so "Selected rooms" with none selected is refused, never sent as `[]`), refuse a `limit` below 1, never send `after_ts` / `before_ts`, and never log the reason (SPEC.md AC-25, §10).
- **Room Recovery and Joins:** The join takes a room ID (form-encoded) or an alias (`Uri.EscapeDataString`), servers only with a room ID, and only local users (`MatrixIdHelper.IsLocalUserId`, not `IsOnServer`); make room admin takes room IDs only, doesn't check the target's server, and sends `{}` for the signed-in admin (`MakeRoomAdminRequest` with a `null` `user_id`, which `PostAsJsonAsync` drops). Both pages join through `IRoomService.JoinUserToRoomAsync`; `TuwunelAdminGateway.JoinUserToRoomAsync` adds Synapse's invite first. Both join dialogs split their servers with `Components/Shared/JoinServerInput` and return a `RoomJoinRequestViewModel`; make room admin returns the user ID as a `string` (SPEC.md AC-26–AC-28, §10).
- **What Tuwunel Refuses:** SPEC.md AC-17 and §10 list each operation `TuwunelAdminGateway` refuses or corrects, and why. Before you lift a refusal, check the endpoint on the [status page](./docs/reference/tuwunel-admin-api-v2.0.0.md) and in the handler of the Tuwunel release that serves it. `TuwunelAdminGateway` sets a `creation_ts` of `0` to `null`, shown as "unknown". A read that a page runs by itself passes `logRefusal`; refused actions log their error. The dashboard reads the user count with its own `name` request, so a refused latest-users read doesn't take the count with it.
- **Server Detection:** `MatrixAuthGateway` picks `TuwunelAdminGateway` for the Tuwunel brand (any casing), `SynapseAdminGateway` for Synapse and unknown brands that serve the admin API, and `GenericMatrixGateway` otherwise; the version minimums are in SPEC.md AC-17 and AC-29. Today's `SynapseAdminGateway` is not the SDK-based `[Obsolete]` class of that name removed in #397.

### App level

- **Serilog Configuration Names:** Every enricher and sink named in `appsettings.json` (`Serilog:Enrich`, `Serilog:WriteTo`) needs its package referenced: Serilog skips a name it can't resolve and reports it only to its `SelfLog`, which the app doesn't enable (#498). `LoggingConfigurationTests` fails on such a report; a test that enables `SelfLog` joins `[Collection(SerilogSelfLogCollection.Name)]`, which runs alone.
- **Dynamically Wired Code:** These have no static caller in `src/` but are used at run time, so never delete, rename or move them as dead code (REFACTOR_RULES.md §3):
  - `AesXmlDecryptor`: Data Protection writes its type name into every key file in `./keys`, so renaming it or changing its namespace makes the existing keys unreadable and invalidates every cookie and stored session.
  - `[JSInvokable] RoomGalleryGrid.OnSentinelIntersected` (called from `gallery-interop.js`), and the JS modules imported by path string (`./js/auth-bridge.js`, `./js/gallery-interop.js`, `./js/timezone-interop.js`).
  - Controller actions (routed by `[controller]/[action]`; JS and `NavigationManager` use their URLs), `PartialMediaResult.ExecuteResultAsync` (MVC result pipeline), `IAppTheme` implementations (reflection), `ClientIdentityCircuitHandler` (DI), the request/response DTOs in `Models/` and the private DTOs in `HomeserverDiscoveryClient` (`System.Text.Json`), and `public partial class Program` (`WebApplicationFactory<Program>`).
  - `internal` members that only tests call (through `InternalsVisibleTo`; the gateway's only to `SynapseAdmin.Gateways.Tests`), such as `UserService.MediaStatisticsSearchTerm`, `SynapseAdminGateway.Build*Url` and `LoginRateLimiter.IsAllowed`, are test hooks.

## Further Documentation

- [ARCHITECTURE.md](./docs/ARCHITECTURE.md) – system context, N-tier design, flows, ADRs, and risks
- [SPEC.md](./docs/SPEC.md) – living system specification: requirements, acceptance criteria, edge cases and server differences (§10)
- [docs/reference/homeserver-behavior.md](./docs/reference/homeserver-behavior.md) – what Synapse and Tuwunel do with each endpoint the app calls, from their source code
- [TESTING.md](./docs/TESTING.md) – test projects, test doubles, and bUnit/MudBlazor behavior that breaks component tests
- [README.md](./README.md) – installation, Docker, reverse proxy, and scaling guide
- [DOCKERHUB.md](./DOCKERHUB.md) – the Docker Hub repository description: README.md's user-facing sections, kept in step with it
- [THEMING.md](./docs/THEMING.md) – adding reflection-discovered MudBlazor `IAppTheme` themes
- [LOCALIZATION.md](./docs/LOCALIZATION.md) – adding `.resx` languages and UI cultures
- [CODEREVIEWTEMPLATE.md](./docs/CODEREVIEWTEMPLATE.md) – how to review: scope, severities, finding format, deliberate choices not to flag, and the report template
- [PLAN.md](./PLAN.md) & [TODO.md](./TODO.md) – single-task implementation plan and execution checklist (cleared/reset per task)
- [docs/templates/](./docs/templates/) – generic templates for AGENTS.md, ARCHITECTURE.md and SPEC.md (which ours follow), CLAUDE.md, PLAN.md, TODO.md, ADRs, the code review guide and the third-party notices
- [docs/archive/2026-11-refactor-plan.md](./docs/archive/2026-11-refactor-plan.md) – the completed refactor (2026-11, archived): what each task changed and why, the standing decisions (§6.2), the private names tests reach by reflection (§0) and the analyzer audit commands (§1.2)
- [REFACTOR_RULES.md](./docs/REFACTOR_RULES.md) – rules for behavior-preserving refactors
- [synapse-admin-api-v1.167.0.md](./docs/reference/synapse-admin-api-v1.167.0.md) – Synapse Admin API reference: the official Admin API pages of Synapse v1.167.0 in one file. The file is named for the Synapse release it holds (`synapse-admin-api-v<version>.md`): a newer release replaces it under its own name, and the links to it change with it
- [tuwunel-admin-api-v2.0.0.md](./docs/reference/tuwunel-admin-api-v2.0.0.md) – Tuwunel's official Synapse Admin API status page (v2.0.0 and v1.8.1): which endpoints Tuwunel serves, without parameters or behavior. The file is named for the latest Tuwunel release it holds (`tuwunel-admin-api-v<version>.md`), the same way. Neither reference says which server versions the app supports: README.md's "Supported Versions" table and SPEC.md hold that
