# Architecture

**Last updated:** 2026-12-11
**Maintainer(s):** Benjamin Aicheler

## 1. Context

- **Business purpose:** SynapseAdmin.NET is a self-hosted, browser-based administration console for Matrix homeservers—targeting Synapse (>= 1.145.0) and Synapse-Admin-API-compatible servers (such as Tuwunel >= 1.8.2). It replaces manual CLI/SQL administration and provides homeserver operators with a unified UI for user lifecycle management, room & media auditing, content moderation (quarantine, protection, history purging, event reports, unredacted event forensics), registration tokens, federation monitoring, server notices, and database background updates.
- **Users / actors:**
  - **Homeserver Administrator:** Authenticates using Matrix username/password credentials or an existing Matrix access token over HTTPS (or localhost HTTP) to inspect and administer a target homeserver. The application is intended strictly for homeserver administrators rather than general Matrix end users.
  - **Reverse Proxy / TLS Terminator (optional infrastructure actor):** Terminates TLS for remote/LAN deployments and forwards `X-Forwarded-For` and `X-Forwarded-Proto` headers so `Secure` authentication cookies and per-IP login rate limiting function correctly.
- **External systems:**
  - **Target Matrix Homeserver (Synapse >= 1.145.0, Tuwunel >= 1.8.2, or generic Matrix server):** Source of truth for all Matrix state, authentication, media, and administration operations via `/.well-known/matrix/*`, `/_matrix/client/*`, `/_matrix/federation/v1/version`, and `/_synapse/admin/*`.
  - **Google Fonts CDN (`fonts.googleapis.com`):** Delivers the `Roboto` web font referenced in `src/SynapseAdmin/Components/App.razor`.
  - **GitHub / GHCR / Docker Hub (CI/CD & distribution only):** GitHub hosts source, CI workflows and Dependabot; GHCR (`ghcr.io/benjamin-aicheler/synapseadmin.net`) and Docker Hub (`docker.io/benjaminaicheler/synapseadmin.net`) host the same signed container images.

```mermaid
flowchart LR
    Admin["Homeserver Administrator (Browser)"] --> Proxy["Reverse Proxy / TLS Terminator (Optional)"]
    Proxy --> App["SynapseAdmin.NET (.NET 10 Blazor Server + MVC)"]
    Admin -->|Direct localhost HTTP| App
    Admin -.->|Roboto font| Fonts["Google Fonts CDN"]
    App -->|".well-known / CS API / Federation / Admin API"| HS["Matrix Homeserver (Synapse / Tuwunel / Generic)"]
    App <-->|Encrypted keys & logs| Disk["Host Storage (./keys, ./logs)"]
```

## 2. Quality Goals & Constraints

| Priority | Quality goal | Description / target |
|---|---|---|
| 1 | Security & SSRF Isolation | Enforce HTTPS and block private/internal IP targets by default (`IHomeserverDestinationPolicy` + `HOMESERVER_ALLOWLIST`); encrypt Data Protection keys at rest with AES-256-GCM (`DP_PASSPHRASE`); bind session cookie handoff to the initiating browser without URL tokens; sanitize logs and localize safe error messages; run container as non-root `app` (`UID 1654`). |
| 2 | Protocol Compatibility & SDK Isolation | Support Synapse >= 1.145.0, Tuwunel >= 1.8.2, and generic Matrix fallback via `IMatrixGateway` / `SynapseAdminGateway` / `TuwunelAdminGateway` without modifying the `LibMatrix` / `ArcaneLibs` git submodules; tolerate upstream JSON/timestamp/field quirks. |
| 3 | Architectural Cleanliness & Testability | Enforce N-Tier separation (UI -> Services -> Gateways), interface extraction (`Interfaces/`) for every service/gateway, ViewModel isolation, and automated coverage via xUnit, bUnit, and `WebApplicationFactory`. |
| 4 | Streaming & UI Responsiveness | Stream media downloads/previews directly without full-body buffering (`ResponseOwningStream`), relay HTTP byte ranges (`206`/`416`), validate existence before `304`, paginate large tables server-side, and propagate `CancellationToken` cleanly. |
| 5 | Operational Simplicity | Zero local database requirement (stateless relative to Matrix domain data); single-container deployment with file-backed keys/logs. No fixed SLA, uptime, or concurrency targets are mandated by the project. |

**Constraints:**

- **Runtime & UI stack:** .NET 10 (`net10.0`), Blazor Server (`InteractiveServerRenderMode` with `prerender: false`), MudBlazor 9.14.0, Serilog 10.0.0.
- **Git submodule boundary:** `LibMatrix` and `ArcaneLibs` are included as git submodules (`LibMatrix/` on branch `SynapseAdmin.NET`) and must not be modified locally for Synapse Admin workarounds.
- **Licensing (AGPL-3.0):** The application and its `LibMatrix` / `ArcaneLibs` dependencies are licensed under AGPL-3.0, requiring remote network interaction source disclosure (`LICENSE`, `README.md`, `About.razor`). [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md) lists every shipped third-party component with its copyright notice and license; the About page links to it and to the LibMatrix and ArcaneLibs forks the app is built from instead of repeating the list (#709).
- **HTTPS / Secure cookie policy:** Authentication cookies enforce `CookieSecurePolicy.Always`. Local loopback HTTP works directly; remote/LAN access requires a TLS-terminating reverse proxy.
- **Stateful SignalR circuits & process-local caching:** Blazor Interactive Server maintains per-session SignalR circuits, and built-in caches/rate-limit stores use `IMemoryCache`. Multi-replica deployments require sticky sessions and shared `/app/keys` (plus an optional distributed `ILoginRateLimitStore`).
- **No dedicated database / operator-managed compliance:** No local relational or document DB is used; all Matrix data remains on the target homeserver, while only encrypted keys, rolling logs, and in-memory caches live on the host. Hosting, retention, and regulatory/GDPR compliance are at the discretion of each self-hosting administrator.

## 3. Building Blocks / Components

```mermaid
flowchart TB
    subgraph Browser["Browser"]
        UI_Client["Blazor SignalR Client + JS Interop"]
        Media_Client["Browser Media / Download / Cookie Requests"]
    end

    subgraph Presentation["Presentation & HTTP Entry Points (src/SynapseAdmin)"]
        Pages["Components/Pages & Layout (.razor / .razor.cs)"]
        Controllers["Controllers (AuthController, MediaController, CultureController)"]
    end

    subgraph Application["Application Layer (Services & Interfaces)"]
        DomainServices["Domain Services (User, Room, Media, Federation, EventReport, EventForensics, RegistrationToken, BackgroundUpdates)"]
        SessionServices["Session & Security Services (MatrixSessionService, MatrixAuthenticationStateProvider, SessionBridgeService, AuthCookieService, LoginRateLimiter)"]
        UiServices["UI Support Services (ThemeService, TimeZoneService)"]
    end

    subgraph Infrastructure["App Infrastructure (src/SynapseAdmin)"]
        Policy["HomeserverDestinationPolicy"]
        SecurityInfra["ClientIdentityProvider / CircuitHandler + AesXmlEncryptor/Decryptor"]
    end

    subgraph GatewayLib["Gateway Library (src/SynapseAdmin.Gateways)"]
        Discovery["HomeserverDiscoveryClient"]
        AuthGw["MatrixAuthGateway"]
        Gateways["SynapseAdminGateway / TuwunelAdminGateway / GenericMatrixGateway / MatrixGatewayBase"]
    end

    subgraph SDK["Git Submodules"]
        LibMatrix["LibMatrix + LibMatrix.EventTypes + ArcaneLibs"]
    end

    UI_Client <-->|SignalR| Pages
    Media_Client -->|HTTPS / Cookies| Controllers
    Pages --> DomainServices
    Pages --> SessionServices
    Pages --> UiServices
    Controllers --> SessionServices
    Controllers --> DomainServices
    DomainServices --> SessionServices
    DomainServices --> Gateways
    SessionServices --> AuthGw
    SessionServices --> SecurityInfra
    AuthGw --> Discovery
    Discovery -->|IHomeserverDestinationPolicy| Policy
    AuthGw --> Gateways
    Gateways --> LibMatrix
```

| Component | Location in repo | Responsibility | Depends on |
|---|---|---|---|
| Presentation Pages & Layout | `src/SynapseAdmin/Components/` | Routed Blazor pages (18 `@page` routes + dialogs + `MainLayout`, `NavMenu`), shared components and helpers in `Components/Shared` (`RoomGalleryGrid`, `UserDevicesPanel` and `UserConnectionsPanel` for the user page's device tabs, `DialogPresets`, `MediaPreviewLauncher`, and `StatusPoller` for long-running homeserver operations), code-behind `.razor.cs`, JS interop (`wwwroot/js/`), ViewModel binding, and stale-selection cancellation on detail pages. | `Interfaces/`, `Models/ViewModels/`, MudBlazor, `IStringLocalizer` |
| HTTP Controllers | `src/SynapseAdmin/Controllers/` | Cookie bridge sign-in/out (`AuthController`), authorized conditional/ranged media streaming (`MediaController`, `PartialMediaResult`), and culture cookie switching (`CultureController`). | `ISessionBridgeService`, `IMatrixSessionService`, `IMediaService`, ASP.NET Core MVC/Antiforgery |
| Domain Services | `src/SynapseAdmin/Services/` & `Interfaces/` | Business logic, Matrix orchestration, ViewModel mapping (`Extensions/Mapping/`), caching room names/active purges (`RoomService`) and active user redactions (`UserRedactionService`), media deduplication, and `OperationResult` error wrapping (`GatewayCallExtensions`). | `IMatrixSessionService`, `IMatrixGateway`, `IMemoryCache`, `ILogger<T>`, `IStringLocalizer` |
| Session, Auth & Rate Limiting | `src/SynapseAdmin/Services/` & `Interfaces/` | Blazor `AuthenticationStateProvider` (`MatrixAuthenticationStateProvider`, which components use as `IMatrixAuthStateService`; `ProtectedLocalStorage`), session lifecycle (`MatrixSessionService`), browser-bound bridge (`SessionBridgeService`, `AuthCookieService`), and dual-key login throttling (`LoginRateLimiter`, `MemoryLoginRateLimitStore`). | `IMatrixAuthGateway`, `IClientIdentityProvider`, `AntiforgeryStateProvider`, `IMemoryCache` |
| UI Support Services & Themes | `src/SynapseAdmin/Services/` & `Infrastructure/Themes/` | Reflection-discovered themes (`IAppTheme` + 12 themes), persisted light/dark mode (`ThemeService`), and browser IANA timezone conversion (`TimeZoneService`). | `ProtectedLocalStorage`, `IJSRuntime` |
| Gateway & Discovery Layer | `src/SynapseAdmin.Gateways/` (ADR 0007), namespace `SynapseAdmin.Gateways` (ADR 0008): `Infrastructure/`, `Interfaces/`, the wire DTOs in `Models/Requests/` and `Models/Responses/`, the gateway's exceptions, `IHomeserverDestinationPolicy`, `RoomSortKeys`, `LoggingExtensions` | Policy-enforced `.well-known` discovery & password login (`HomeserverDiscoveryClient`), gateway factory & caching (`MatrixAuthGateway`), DI registration (`AddMatrixGateways`), Synapse Admin API HTTP & JSON handling (`SynapseAdminGateway`, `JsonStringConverter`), Tuwunel's deviations (`TuwunelAdminGateway`), media stream ownership (`ResponseOwningStream`), and generic fallback (`GenericMatrixGateway`). | `LibMatrix`, `IHomeserverDestinationPolicy`, `IMemoryCache` |
| Security & Data Protection | `src/SynapseAdmin/Infrastructure/Security/` & `DataProtection/` | SSRF/cleartext destination policy (`HomeserverDestinationPolicy`, the app's implementation of the gateway's `IHomeserverDestinationPolicy`), SignalR circuit IP capture (`ClientIdentityCircuitHandler`, `ClientIdentityProvider`), and AES-256-GCM key ring encryption (`AesXmlEncryptor`, `AesXmlDecryptor`). | ASP.NET Core DataProtection, `IConfiguration`, `IHttpContextAccessor` |
| Matrix SDK Submodules | `LibMatrix/` | Underlying Matrix client models, `AuthenticatedHomeserver*`, `MatrixHttpClient`, and `MxcUri` utilities. | `ArcaneLibs` |
| App Test Suite | `tests/SynapseAdmin.Tests/` | xUnit unit tests, bUnit component tests (`Components/` with `DetailPageTestBase` and `Stub`), app test doubles and bUnit defaults (`TestSupport/`), and `WebApplicationFactory` integration tests. Uses the gateway only through its public API. | `SynapseAdmin`, `SynapseAdmin.Gateways` (public API), `SynapseAdmin.TestSupport`, xUnit, bUnit, `Microsoft.AspNetCore.Mvc.Testing` |
| Gateway Test Suite | `tests/SynapseAdmin.Gateways.Tests/` | Gateway characterization tests against Kestrel fake homeservers, capability probe, discovery and login, URL builders, gateway cache (ADR 0007). Never references the app. | `SynapseAdmin.Gateways` (with internals), `LibMatrix`, `SynapseAdmin.TestSupport`, xUnit, ASP.NET Core (fake homeservers only) |
| Shared Test Support | `tests/SynapseAdmin.TestSupport/` | Test doubles both test projects use (`RecordingLogger<T>`, `LoopbackServer`, `DirectConnections`); see [TESTING.md](./TESTING.md). | `Microsoft.Extensions.Logging.Abstractions` |

### Layering & dependency rules

- **Presentation -> Interfaces & ViewModels only:** `.razor` and `.razor.cs` files must use the code-behind pattern (no inline `@code` blocks), bind only to `Models/ViewModels/`, check server capabilities via `IMatrixGateway.SupportsAdminApi` rather than concrete gateway type checks, and use the login state through `IMatrixAuthStateService` rather than the concrete `MatrixAuthenticationStateProvider`.
- **Services -> Gateways via Interfaces:** Every service has an `I*Service` interface in `Interfaces/` and interacts with Matrix exclusively through `IMatrixAuthGateway` / `IMatrixGateway`. All service methods return `OperationResult` or `OperationResult<T>` and run their gateway calls through `GatewayCallExtensions.RunGatewayCallAsync`, which turns `OperationCanceledException` into a silent `Cancelled()` result (`Severity.Normal`) and any other exception into a logged failure with a localized, user-safe message (§8). Services map DTOs to ViewModels with the extension methods in `Extensions/Mapping/`.
- **Gateways encapsulate wire & SDK concerns:** Gateways own HTTP calls, URI encoding, JSON type coercion (`SynapseCompatibilityJsonOptions`), and response disposal (`ResponseOwningStream`), never exposing raw `HttpResponseMessage` or raw `LibMatrix` objects to the UI. An error that a caller tells apart leaves the gateway as one of its own exception types (`HomeserverNotAllowedException`, `HomeserverRateLimitedException`, `OperationNotSupportedByHomeserverException`), never as a `LibMatrix` exception.
- **Synapse Admin API as the contract (ADR 0006):** Presentation and services follow the Synapse Admin API and never vary by homeserver; only the gateway layer knows the server type. A gateway corrects a compatible server's deviation so that its result matches Synapse's (`TuwunelAdminGateway` reverses the room list's sort direction, #541), and throws `OperationNotSupportedByHomeserverException` (a `NotSupportedException`) for an operation whose result it can't match; `GenericMatrixGateway` throws it for every admin operation.
- **Gateway library (ADR 0007):** The gateway layer is its own assembly, `SynapseAdmin.Gateways`, a plain `Microsoft.NET.Sdk` class library without ASP.NET Core. The app references it, and it references `LibMatrix` with `PrivateAssets="compile"`, so the app and its tests get the `LibMatrix` and `ArcaneLibs` DLLs at run time but can't compile against them; only the gateway tests reference `LibMatrix` themselves. The app registers the gateways with `AddMatrixGateways(policy)` (`GatewayServiceCollectionExtensions`), which a bare `ServiceCollection` without a host can call as well. It doesn't call `LibMatrix`'s `AddRoryLibMatrixServices`: nothing resolves the services it registers. Its namespaces are its own (ADR 0008): the app's folder layout under `SynapseAdmin.Gateways` (`SynapseAdmin.Gateways.Infrastructure`, `.Interfaces`, `.Models`, `.Models.Requests`, `.Models.Responses`, `.Extensions`), so no namespace spans both assemblies, and its wire DTOs are named for what they hold, without a prefix, and never with the name of a public `LibMatrix`, `ArcaneLibs` or app type. The gateway's `Models/` holds the DTOs and its exceptions, the app's `OperationResult` and `ViewModels/`. The gateway decides how to talk to a homeserver, the app where it may connect: `HomeserverDestinationPolicy` stays in the app, and the gateway only calls it through `IHomeserverDestinationPolicy`, whose three members are the checks the gateway makes (entered URL, every requested URL, every resolved address). The concrete gateways are `internal`, so the app reaches them only through `IMatrixAuthGateway` and `IMatrixGateway`, and no public gateway type shows a `LibMatrix` or `ArcaneLibs` type. Boundary tests on both sides enforce this: `GatewayAssemblyBoundaryTests` (no app, MudBlazor or ASP.NET Core reference, no policy implementation, the concrete types not public, the three policy members, internals visible only to the gateway tests, no SDK type in the public API), `GatewayNamingTests` (every gateway type under `SynapseAdmin.Gateways`, no DTO with a `Gateway` or `Synapse` prefix or a `Result` suffix, or a nested DTO repeating its outer type's name, no public type with the name of a public SDK type) and `AppBoundaryTests` (no app type in the gateway namespaces or with a gateway type's name, no `LibMatrix` or `ArcaneLibs` reference in the app or its tests, `ServerBrand` named only by the dashboard). `DestinationPolicyHookTests` checks that discovery and login ask the policy at every step.
- **Submodule isolation:** `LibMatrix/` and `ArcaneLibs/` are treated as immutable upstream dependencies; missing Synapse Admin endpoints are implemented in `SynapseAdminGateway` and `Models/`, and server quirks in the server's own gateway class (ADR 0006).

## 4. Data

- **Main entities:**
  - *Matrix Administration DTOs & ViewModels (transient):* Users, user memberships, user media uploads & totals, rooms, room state/members/messages/media, room directory entries, event reports, raw Matrix events (forensics), registration tokens, federation destinations, background update jobs, and server notices.
  - *Session identity:* `UserId`, `Username`, `Homeserver`, and `AccessToken` stored as ASP.NET Core authentication claims and encrypted `ProtectedLocalStorage` entries.
- **Storage:**
  - **Application database:** None. The target Matrix homeserver persists all domain state.
  - **Host filesystem (mounted volumes `./keys` and `./logs`):**
    - `/app/keys`: ASP.NET Core Data Protection XML key ring, encrypted at rest using PBKDF2-SHA256 (100,000 iterations) + AES-256-GCM derived from `DP_PASSPHRASE` (or unencrypted with a startup warning if `DP_PASSPHRASE` is unset).
    - `/app/logs`: Serilog daily rolling JSON logs (`logs/log-.txt`), retaining up to 7 files by default (`appsettings.json`).
  - **Browser storage & cookies:**
    - `ProtectedLocalStorage`: Data-Protection-encrypted `matrix_homeserver`, `matrix_access_token`, `app_theme_id`, `app_dark_mode`.
    - Cookies: `.AspNetCore.Cookies` (encrypted auth claims, 1-day expiration, `HttpOnly`, `Secure`, `SameSite=Lax`), ASP.NET Core antiforgery cookie, and `.AspNetCore.Culture` (`Secure`, 1-year expiration).
  - **In-process `IMemoryCache`:**
    - Homeserver discovery endpoints (`matrix_discovery:*`, 10 min TTL).
    - Authenticated `IMatrixGateway` instances (`matrix_gateway:*`, 15 min sliding / 1 h absolute TTL; concurrent creations coalesced per key).
    - Session bridge entries (`session_bridge:*`, 60 s TTL, single-use).
    - Login rate-limit buckets (`login_ratelimit:*`, 1 min fixed window).
    - Room name lookups (`room_name:{homeserver}:{roomId}`, 30 min sliding / 2 h absolute TTL) and active room history purge IDs (`active_purge:{homeserver}:{roomId}`, 24 h TTL) in `RoomService`, and the running redaction of each user's events (`active_redaction:{homeserver}:{userId}`, 24 h TTL) in `UserRedactionService`. `{homeserver}` is the lower-cased homeserver URL, so sessions on different homeservers never share entries.
- **Data ownership:** The target Matrix homeserver is the sole source of truth for all Matrix entities and permissions. `SynapseAdmin.NET` owns only local operational logs, Data Protection key material, and ephemeral session/UI caches.
- **Personal data (PII):** Matrix user IDs, display names, event/message payloads, media metadata, client IP addresses (for rate limiting and audit logs), and access tokens transit the server. Passwords are never persisted (forwarded only during `m.login.password`). Untrusted strings are sanitized via `.SanitizeForLogging()` before logging. Log retention beyond the 7-day rolling log default and GDPR governance are left to the deploying administrator.

## 5. Key Flows

### Flow: Login, SSRF-Checked Discovery & Browser-Bound Cookie Bridge

```mermaid
sequenceDiagram
    participant B as Browser (Login.razor)
    participant AuthP as MatrixAuthenticationStateProvider
    participant Sess as MatrixSessionService
    participant RL as ILoginRateLimiter
    participant Disc as HomeserverDiscoveryClient
    participant Gw as MatrixAuthGateway
    participant Br as SessionBridgeService
    participant Ctrl as AuthController (/Auth/SignIn)

    B->>AuthP: Submit credentials or access token
    AuthP->>Sess: LoginAsync / LoginWithTokenAsync
    Sess->>RL: TryAcquire(clientIp [, homeserver|user])
    RL-->>Sess: Allowed / Throttled
    Sess->>Gw: ResolveHomeserverAsync & LoginAsync / GetAuthenticatedAsync
    Gw->>Disc: DiscoverAsync (.well-known & versions) + Login POST
    Note over Disc: HomeserverDestinationPolicy validates entry, redirects, and resolved socket IPs
    Disc-->>Gw: HomeserverEndpoints + AccessToken
    Gw-->>Sess: SynapseAdminGateway / TuwunelAdminGateway / GenericMatrixGateway
    Sess-->>AuthP: OperationResult.Ok
    AuthP->>B: Save encrypted token & homeserver to ProtectedLocalStorage
    B->>Br: AuthCookieService creates 60s bridge bound to antiforgery token
    B->>Ctrl: JS fetch POST /Auth/SignIn { key } + RequestVerificationToken header
    Ctrl->>Br: TryConsumeBridge (atomic Interlocked claim)
    Ctrl-->>B: 204 No Content + Set-Cookie .AspNetCore.Cookies
    B->>B: Navigate("/", forceLoad: true)
```

*(Note: If a returning browser loads a Blazor circuit from `ProtectedLocalStorage` without an active HTTP auth cookie, `NavMenu.CheckSessionSync` triggers the same `AuthCookieService` bridge automatically, provided the origin is HTTPS or loopback.)*

*(Note: `AuthCookieService` is the only way to start the handoff; `Login` and `NavMenu` both use it. The bridge key is bound to the circuit's antiforgery token. `AuthController.SignIn` rejects a request whose token doesn't match without consuming the key, so such a request can't burn the key before the right browser redeems it.)*

### Flow: Authorized Media Streaming, Conditional Caching & Range Forwarding

```mermaid
sequenceDiagram
    participant B as Browser
    participant MC as MediaController (/Media/*)
    participant Sess as MatrixSessionService
    participant Gw as MatrixGatewayBase
    participant HS as Matrix Homeserver

    B->>MC: GET /Media/Preview, Download, Avatar (Cookie, optional Range / If-None-Match / If-Range)
    MC->>Sess: RestoreSessionAsync(Homeserver, AccessToken)
    MC->>Gw: OpenMediaAsync(mxcUri, validated single Range)
    Gw->>HS: GET /_matrix/client/v1/media/download/... (ResponseHeadersRead)
    alt Server returns M_UNRECOGNIZED or bare 404/405
        Gw->>HS: Fallback GET /_matrix/media/v3/download/...
    end
    HS-->>Gw: Upstream headers (200 / 206 / 416 / 404)
    alt Object missing or quarantined
        MC-->>B: 404 Not Found (never 304)
    else If-None-Match matches mxc ETag or *
        MC->>Gw: Dispose unread MediaDownload
        MC-->>B: 304 Not Modified (ETag, Cache-Control: private, no-cache)
    else Upstream 206 Partial Content
        MC-->>B: 206 Partial Content via PartialMediaResult (relays Content-Range)
    else Upstream 200 OK
        MC-->>B: 200 OK streamed via ResponseOwningStream (X-Content-Type-Options: nosniff + CSP if needed)
    end
```

*(Notes: `MediaController` forwards a `Range` only if it is a single `bytes` range and any `If-Range` validator strongly matches the media's `ETag` (#372); otherwise it requests the whole file. A `304` disposes the opened download unread. `Download` and `Preview` set `X-Content-Type-Options: nosniff` themselves, although the global middleware already adds it: this is deliberate defense in depth for user-uploaded content (#396). `Preview` adds a sandboxing `Content-Security-Policy` for SVG, HTML and every type that isn't an image, video or audio.)*

### Flow: Homeserver Capability Probing & Stale-Selection Guard on Detail Pages

1. **Capability detection:** During `MatrixAuthGateway.CreateAuthenticatedGatewayAsync`, the gateway initializes `AuthenticatedHomeserverSynapse` or `AuthenticatedHomeserverGeneric`, queries `/_matrix/federation/v1/version` (identifying `Synapse >= 1.145.0` or `Tuwunel >= 1.8.2`), and actively probes `/_synapse/admin/v1/server_version`. When discovery already identified Synapse, the federation query is skipped and the `server_version` answer decides the minimum. A version the probe can't read counts as new enough; a server whose brand couldn't be resolved isn't checked against the Synapse minimum (#612). `IsTuwunelAdminCapable` drops a suffix after the first `-` before it compares (1.8.1 doesn't serve seven endpoints the app calls), and `IsSynapseAdminCapable` reads only the release number at the start of the version (SPEC.md AC-29). A failed probe is soft (no admin API, or the default brand and version), but a cancelled one propagates: every probe catch is `catch (Exception) when (!cancellationToken.IsCancellationRequested)`, because a cancellation caught as a failed probe cached a gateway without the admin API for the whole session (#391, #443, #444). A server that answers the admin API receives `TuwunelAdminGateway` when the federation reports the Tuwunel brand (in any casing), and `SynapseAdminGateway` otherwise, including a server whose brand couldn't be resolved (`SupportsAdminApi = true` for both); all others receive `GenericMatrixGateway` (`SupportsAdminApi = false`). Services call every gateway with Synapse's documented semantics, and `TuwunelAdminGateway` overrides the methods where Tuwunel deviates, such as the room list's sort direction (#541, ADR 0006). The brand is kept only for display.
2. **Stale-selection protection:** When Blazor reuses a detail page (`RoomDetails`, `UserDetails`) across route parameter changes (e.g., `/rooms/A` -> `/rooms/B`), `OnParametersSetAsync` synchronously cancels the previous selection's `CancellationTokenSource`, clears the displayed model and `_displayed*Id` before the first `await`, discards late responses, and re-verifies the captured target ID after user confirmation before executing destructive actions.

### Flow: Long-Running Room Operations (History Purge & Room Deletion)

Synapse runs a history purge and a room deletion in the background and only returns a job ID. `RoomDetails` follows both the same way; what the admin sees is in SPEC.md (FR-5, AC-5, AC-11, §10).

```mermaid
sequenceDiagram
    participant Page as RoomDetails
    participant RS as RoomService
    participant Cache as IMemoryCache
    participant Poll as StatusPoller
    participant HS as Synapse Admin API

    alt History purge (PurgeHistoryDialog)
        Page->>RS: PurgeRoomHistoryAsync(roomId, …)
        RS->>HS: POST /_synapse/admin/v1/purge_history/{roomId}
        HS-->>RS: { purge_id }
        RS->>Cache: active_purge:{homeserver}:{roomId} = purge_id (24 h)
    else Room deletion (Delete, or Delete and Block)
        Page->>RS: DeleteRoomAsync(roomId, block, purge: true)
        RS->>HS: DELETE /_synapse/admin/v2/rooms/{roomId}
        HS-->>RS: { delete_id }
    end
    Note over Page: Stays on the page: banner shown, room actions disabled
    loop At once, then every 5 s, until the operation is over
        Poll->>RS: GetPurgeHistoryStatusAsync(purge_id) / GetRoomDeletionStatusAsync(delete_id)
        RS->>HS: GET …/purge_history_status/{purge_id} / GET …/rooms/delete_status/{delete_id}
        HS-->>Poll: status (OperationResult)
        Poll->>Page: Apply on the dispatcher, only while the poll is still current
    end
    Note over Page: Banner removed and the result reported, a completed deletion shows the room as deleted
```

1. **Starting:** `PurgeRoomHistoryAsync` keeps the `purge_id` in `IMemoryCache`, because Synapse reports a purge's status only by its ID. `DeleteRoomAsync` returns the `delete_id`, caches nothing, and forgets the room's cached name and tracked purge. A purge answer with an empty `purge_id`, and a deletion answer without a body or a `delete_id`, still count as started, but there is nothing to follow; a purge request without an answer fails.
2. **Opening a room with a running operation:** `OnParametersSetAsync` reads the tracked purge from the cache (`GetActivePurgeId`), so an app restart, or a room page opened on another replica, loses it. It asks Synapse for a running deletion by room ID (`GetActiveRoomDeletionAsync`, `GET /_synapse/admin/v2/rooms/{roomId}/delete_status`, active before scheduled), so the banner also appears after a restart or for a deletion started elsewhere, as long as Synapse keeps the status (its API docs say 24 h after the deletion ends, or until Synapse restarts; v1.165.0's task scheduler keeps finished tasks in its database for 7 days). A failed lookup shows nothing. `TuwunelAdminGateway` refuses the deletion and both status reads (#559, ADR 0006), so on Tuwunel the lookup returns the not-supported warning, which `RoomService` logs at `Debug` and the page ignores.
3. **Polling:** Each operation gets its own `StatusPoller<TStatus>` (`Components/Shared`) on a background task, with its own `CancellationTokenSource`. It checks at once, then every 5 s, and applies each answer on the component's dispatcher only while `IsCurrentPoll` / `IsCurrentDeletionPoll` holds (the poll's token and the operation's ID), so a late answer for another room or an older operation changes nothing (#522). It gives up after 5 failed checks in a row; a check cancelled because the page moved on doesn't count. A route change and `Dispose` cancel both polls. The page supplies what differs: the status read, applying an answer, giving up, the constants and the log calls.
4. **Ending:** A completed purge, or a failed one, clears the cached ID only if it is still that purge (#522). A completed deletion replaces the room data with a "room deleted" state and stops the purge poll. A failed purge or deletion shows only a localized message: `RoomService` logs the homeserver's `error` text. A deletion Synapse no longer knows (`404`, `M_NOT_FOUND`, `M_UNRECOGNIZED`, for which the gateway returns `null`) is `RoomDeletionState.Unknown` and reported as a warning; it doesn't count toward the cap of failed checks. Giving up reports an error.
5. **Room actions:** While a deletion or a purge runs (`IsRoomOperationRunning`), Delete, Delete & Block, Block, Quarantine Media and Purge History are disabled.

`UserDetails` follows a redaction of a user's events (#600, SPEC.md AC-25) like a history purge: `UserRedactionService.StartRedactionAsync` (`POST /_synapse/admin/v1/user/{userId}/redact`) caches the `redact_id` per homeserver and user, the page reads it again when the user opens (`GetActiveRedactionId`) and follows `GET /_synapse/admin/v1/user/redact_status/{redactId}` with its own `StatusPoller`. An unknown ID is `UserRedactionState.Unknown`, not a failed check, an ended redaction clears the cached ID only if it is still that redaction (a compare-and-clear under a static lock, #522), and moving to another user only stops the poll. The service logs only the first 20 `failed_redactions` and the `error` text, sanitized, and never the reason, which room members see and which may name people. `TuwunelAdminGateway` refuses both calls (ADR 0006).

### Flow: Room Gallery Metadata Lookups

`/_synapse/admin/v1/room/{roomId}/media` returns bare `mxc://` URIs, so the gallery's type filters and file-name search need one metadata request per item (no bulk endpoint, #523). What the admin sees is in SPEC.md (FR-6, AC-10, §10); `RoomGalleryGrid` (`Components/Shared`) implements it this way:

1. **Classifying:** the grid classifies the source's items in room order and looks up unknown ones in batches of `PageSize`, at most `MaxLookupBatchesPerLoad` batches per load. An item counts as looked up only once its MXC URI is in `_loadedMetadataMxcs`, so a filter on `MediaType` or `UploadName` checks that set first.
2. **No metadata vs failed lookup:** only `null` from `GetMediaMetadataAsync` (`404 M_NOT_FOUND`, which Synapse and Tuwunel send for unknown and uncached remote media) means "no metadata"; that item is never looked up again. Any other failure is flagged by `RoomService` (`RoomMediaItemViewModel.MetadataLookupFailed`) and kept in `_failedMetadataMxcs` for the current filter pass (`FilterMatch.LookupFailed`, hidden and counted); the next pass (a filter change) looks it up once more (#623).
3. **Retry:** Retry doesn't start a new pass. It looks up the failed items where they are, in room order and at most `MaxLookupBatchesPerLoad` batches, and `ReclassifyCheckedItems` puts the new matches in place while every shown item stays shown (#654).
4. **Late answers:** a lookup answer that arrives after a filter change still fills in the metadata it found, but leaves the new pass's `_failedMetadataMxcs` alone (no add, no remove) and shows no snackbar. One that arrives after a room change (`_roomLoad`) is dropped, because the new room's items didn't exist when it was applied (#655). `LoadRoomMedia` raises `_batchGeneration` before it awaits the room's details, so the previous room's load stops there. A deleted item leaves `_sourceMedia` and `_failedMetadataMxcs` too.
5. **Infinite scroll:** `gallery-interop.js` calls the `[JSInvokable]` `OnSentinelIntersected`, which renders nothing by itself, so it calls `StateHasChanged()` after the last state change. `IntersectionObserver` fires only when the sentinel *enters* the view, so a load that leaves it visible needs another trigger ("Check more").
6. **Duplicates:** the endpoint emits one entry per event reference, and the same MXC URI can appear in `local` or `remote` (#384). `RoomService` keeps the first occurrence and the grid deduplicates again, comparing whole MXC URIs ordinally (never the bare media ID, never case-insensitively).

## 6. Interfaces & Integrations

| Interface | Type | Direction | Format / protocol | Docs |
|---|---|---|---|---|
| Blazor Interactive Server UI (`/`, `/login`, `/users*`, `/rooms*`, `/room-directory`, `/media-maintenance`, `/reports`, `/event-forensics`, `/tokens`, `/federation`, `/notices`, `/background-updates`, `/about`) | Blazor / SignalR | In | HTTPS / WebSockets (HTML + SignalR) | `src/SynapseAdmin/Components/` |
| `AuthController` (`/Auth/SignIn`, `/Auth/SignOutAction`) | HTTP MVC | In | POST JSON `{ key }` + Antiforgery header / GET redirect; Cookie auth | `src/SynapseAdmin/Controllers/AuthController.cs` |
| `MediaController` (`/Media/Avatar`, `/Media/Preview`, `/Media/Download`) | HTTP MVC | In | GET binary stream (`200`, `206`, `304`, `401`, `404`, `416`), `Range` / `ETag` | `src/SynapseAdmin/Controllers/MediaController.cs` |
| `CultureController` (`/Culture/Set`) | HTTP MVC | In | GET query params -> `.AspNetCore.Culture` cookie + redirect | `src/SynapseAdmin/Controllers/CultureController.cs` |
| Matrix Discovery & Login (`/.well-known/matrix/client`, `/.well-known/matrix/server`, `/_matrix/client/versions`, `/_matrix/federation/v1/version`, `/_matrix/client/v3/login`) | REST / JSON | Out | HTTPS (or allowlisted HTTP) via `HomeserverDiscoveryClient` | Matrix CS & Server-Server Specs |
| Matrix Media & CS API (`/_matrix/client/v1/media/download/*`, `/_matrix/media/v3/download/*`, public rooms, room aliases, and on Tuwunel the alias resolution and the room invite before an admin join, #587, #606) | REST / Stream | Out | HTTPS JSON & binary streams via `MatrixGatewayBase` & `LibMatrix` | Matrix CS Spec |
| Synapse Admin API (`/_synapse/admin/v1/*`, `/_synapse/admin/v2/*`, `/_synapse/admin/v3/users`) | REST / JSON | Out | HTTPS JSON via `SynapseAdminGateway` and `TuwunelAdminGateway` (users and their account edits, password reset, suspension and shadow-ban, devices and `whois`, deleting a user's media, redacting a user's events and its status, rooms, room deletion and its status, making a room admin and joining a user to a room, media, quarantine/protect, purge history, event reports, `fetch_event`, registration tokens, federation, server notices, background updates, statistics, `server_version`) | `synapse-admin-api-v1.167.0.md`; Tuwunel's served endpoints: `tuwunel-admin-api-v2.0.0.md` |
| Google Fonts (`fonts.googleapis.com`) | HTTP CDN | Out (Browser) | CSS stylesheet (`Roboto`) | `src/SynapseAdmin/Components/App.razor` |

## 7. Deployment & Infrastructure

- **Environments:**
  - **Local development:** `dotnet run --project src/SynapseAdmin/SynapseAdmin.csproj` (`launchSettings.json` profiles on `http://localhost:5235` and `https://localhost:7256` with `ASPNETCORE_ENVIRONMENT=Development`) or VS Code DevContainer (`.devcontainer/devcontainer.json` with .NET 10, Node 26, `gh` CLI, Claude Code and Codex CLI; their sign-ins are kept in Docker volumes across rebuilds).
  - **Containerized / Production:** Docker multi-stage build (`src/SynapseAdmin/Dockerfile`, `mcr.microsoft.com/dotnet/sdk:10.0` -> `mcr.microsoft.com/dotnet/aspnet:10.0`), executed via `docker-compose.yml` (GHCR image) or `docker-compose.build.yml` (local build) on port `8080`.
- **Hosting:** Self-hosted Docker container (or local .NET process) running as non-root `app` user (`UID 1654`), typically bound to `127.0.0.1:8080:8080` behind a TLS-terminating reverse proxy (Nginx, Caddy, Traefik, etc.), according to the administrator's infrastructure setup. Multi-replica setups require sticky sessions, shared `/app/keys` with matching `DP_PASSPHRASE`, and optionally a distributed `ILoginRateLimitStore` (`README.md`).
- **CI/CD pipeline:**
  - `.github/workflows/dotnet.yml`: Recursive submodule checkout, `dotnet restore`, `dotnet build`, and `dotnet test` on `main` pushes and PRs.
  - `.github/workflows/docker-image.yml`: Multi-architecture (`linux/amd64`, `linux/arm64`) Docker Buildx build, push to `ghcr.io/benjamin-aicheler/synapseadmin.net` and to the Docker Hub repository named by the Actions variable `DOCKERHUB_REPOSITORY` (`benjaminaicheler/synapseadmin.net`; skipped when unset, as in forks; login with the secrets `DOCKERHUB_USERNAME` and `DOCKERHUB_TOKEN`) on `main`/tags/releases, artifact signing with Sigstore `cosign` in both registries, and, on `main`, the Docker Hub repository description from `DOCKERHUB.md` (`peter-evans/dockerhub-description`).
  - `.github/workflows/codeql.yml`: CodeQL security analysis for `actions`, `csharp`, and `javascript-typescript`.
  - `.github/dependabot.yml`: Weekly dependency PRs for NuGet (app and tests), GitHub Actions, Docker base images, and DevContainers (`LibMatrix` submodule is updated manually). It ignores new .NET major versions (the "Stay on .NET 10" rules), so the app stays on .NET 10.
- **.NET version policy:** The app stays on .NET 10 and takes .NET 10 patches automatically: the Dockerfile's `dotnet/sdk:10.0` and `dotnet/aspnet:10.0` tags, `setup-dotnet` `10.0.x` in `dotnet.yml` and `codeql.yml`, and the devcontainer's dotnet feature `10.0` float within .NET 10. To move to a new .NET version, remove Dependabot's "Stay on .NET 10" rules and change the floating versions and the `net10.0` target frameworks by hand.
- **Configuration & secrets management:**
  - `DP_PASSPHRASE`: Environment variable encrypting/decrypting Data Protection keys on disk. Changing it invalidates active cookies and `ProtectedLocalStorage` sessions.
  - `HOMESERVER_ALLOWLIST`: Comma/semicolon-separated allowlist for permitted homeservers, plain-HTTP exceptions (`http://host:port`), and internal CIDR/IP exceptions (fails closed if set with no valid entries).
  - `TRUSTED_PROXIES`: Comma/semicolon-separated proxy IPs or CIDRs for `ForwardedHeadersMiddleware` (`ForwardLimit = 1`); defaults to loopback, RFC 1918, and RFC 4193 ranges.
  - `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_HTTP_PORTS`, `HTTPS_PORT`, `ASPNETCORE_HTTPS_PORTS`.
- **Monitoring / logging / alerting:**
  - Serilog configured in `appsettings.json` outputs to stdout (`Console` sink for `docker logs`) and rolling daily JSON files (`logs/log-.txt`, 7-day retention), enriched with log context properties (`FromLogContext`).
  - No built-in metrics, distributed tracing, or alerting backends are bundled; external log aggregation or monitoring is left to the deploying administrator.

## 8. Cross-cutting Concerns

- **Authentication & authorization:** Blazor Interactive Server auth (`MatrixAuthenticationStateProvider`) restores sessions from encrypted `ProtectedLocalStorage` and syncs with ASP.NET Core Cookie Auth (`.AspNetCore.Cookies`) via the antiforgery-bound `SessionBridgeService` + `AuthController.SignIn`. `Routes.razor` wraps pages in `AuthorizeRouteView` (redirecting unauthenticated users to `/login`), `MediaController` requires `[Authorize]`, admin features check `IMatrixGateway.SupportsAdminApi`, and the upstream homeserver enforces actual admin privileges.
- **Homeserver destination policy (SSRF):** `HomeserverDiscoveryClient` applies `IHomeserverDestinationPolicy` to the entry host, every `.well-known` hop, every redirect, and the resolved socket IP (`SocketsHttpHandler.ConnectCallback`). It requires HTTPS unless `http://host:port` is in `HOMESERVER_ALLOWLIST`, and refuses loopback, link-local, RFC 1918, CGNAT, and ULA addresses. A non-empty allowlist is a hard gate on entry hosts, and an allowlist without valid entries fails closed. `MatrixAuthGateway` builds `AuthenticatedHomeserver*` directly from the validated `WellKnownUris`, and `MatrixSessionService` maps `HomeserverNotAllowedException` to the localized `HomeserverNotAllowed` message. Calls after login are not re-checked at connect time (§10).
- **Client IP & rate limiting:** `ForwardedHeadersMiddleware` (`ForwardLimit = 1`) trusts proxies on loopback, RFC 1918, and RFC 4193 addresses by default, or the `TRUSTED_PROXIES` list. `ClientIdentityCircuitHandler` stores the client IP in `ClientIdentityProvider` when a circuit opens and on every reconnect; outside a circuit, `ClientIdentityProvider` reads the ambient `HttpContext`. A missing IP is logged as a warning and counted in the shared `"unknown"` bucket. `LoginRateLimiter` throttles password logins per IP and per `(homeserver, account)` across IPs, and token logins per IP only (#368). When the homeserver itself rate-limits a login (`429` or `M_LIMIT_EXCEEDED`), `IMatrixAuthGateway` throws `HomeserverRateLimitedException` and `MatrixSessionService` shows the same localized `TooManyLoginAttempts` message. ASP.NET Core's `"auth"` rate limiter guards `POST /Auth/SignIn` separately.
- **Error handling:** Services return `OperationResult` / `OperationResult<T>`. Each gateway call runs through `GatewayCallExtensions.RunGatewayCallAsync`, which reads the session's gateway once, passes it to the call, and applies the policy in one place: no session → `NotAuthenticated`, a gateway's `OperationNotSupportedByHomeserverException` → logged (at `Debug` for a read a page runs by itself, through the optional `logRefusal`) and replaced by the localized "not supported by this homeserver" warning (ADR 0006), any other exception → logged and replaced by the method's localized failure key. `OperationCanceledException` produces `OperationResult.Cancelled()` (`Severity.Normal`), which UI components suppress through `SnackbarExtensions.ShowResult` / `ShowFailure` to avoid noisy error snackbars during navigation; a page that shows a result outside a snackbar (an inline alert) skips it through `OperationResult.IsSilent` (#588). Technical exceptions and `HomeserverNotAllowedException` messages are logged server-side and replaced with safe, localized strings. Production unhandled exceptions route to `/Error`, and missing/error status codes re-execute `/not-found`.
- **Logging & tracing:** `ILogger<T>` is injected across services, gateways, and controllers; untrusted strings (user IDs, room IDs, MXC URIs, proxy headers, homeserver URLs) pass through `LoggingExtensions.SanitizeForLogging()` to strip control chars/newlines and prevent log forging.
- **Caching:** Process-local `IMemoryCache` caches discovery results, authenticated gateways, session bridges, login rate-limit windows, room names, active purge IDs and active user redaction IDs. Media responses use `Cache-Control: private, no-cache` with deterministic `mxc://` SHA-256 `ETag`s so deletions/quarantines take effect immediately while saving body transfers on `304`.
- **Internationalisation:** Standard `.NET` `IStringLocalizer<SharedResources>` (`Resources/SharedResources*.resx`) combined with `MudBlazor.Translations` for `en-US` (default), `de-DE`, and `fr-FR`, switched via `CultureController.Set` and RTL-aware in `MainLayout`. Timestamps are converted to the browser's IANA timezone via `ITimeZoneService` (`timezone-interop.js`), never server-local time.
- **Performance:** Non-buffering media streaming (`ResponseOwningStream`), upstream HTTP range forwarding (`206`/`416`), server-side pagination for users/rooms/user-media/event-reports, infinite-scroll `IntersectionObserver` (`gallery-interop.js`) in room galleries, `Task.WhenAll` concurrency for dashboard/detail loading, and prompt cancellation on route switches.

## 9. Architecture Decisions

*(There is currently no `docs/adr/` directory in the repository; the table below summarizes the key architectural decisions directly reflected in the codebase and `AGENTS.md`.)*

| ADR | Decision | Status | Date |
|---|---|---|---|
| 0001 | Isolate `LibMatrix` / `ArcaneLibs` submodules behind `IMatrixGateway` and `SynapseCompatibleAdminGateway` (renamed `SynapseAdminGateway` by ADR 0006; it superseded the former SDK-based class of that name, removed in #397) to support Synapse, Tuwunel >= 1.8.1, and API quirks (`JsonStringConverter`) without modifying submodules. Since ADR 0007 the assembly boundary enforces the isolation: the app and its tests can't compile against `LibMatrix` or `ArcaneLibs` (`PrivateAssets="compile"` on the gateway's references), `AppBoundaryTests` checks that neither references them, and `GatewayAssemblyBoundaryTests` that no public gateway type shows one of their types. | Accepted | 2026 |
| 0002 | Synchronize Blazor Interactive Server sessions with ASP.NET Core MVC auth cookies via a 60s single-use, antiforgery-bound `SessionBridgeService` (`POST /Auth/SignIn`), never passing secrets or bridge keys in URLs. | Accepted | 2026 |
| 0003 | Route all unauthenticated discovery and password login through `HomeserverDiscoveryClient` + `IHomeserverDestinationPolicy` (`HOMESERVER_ALLOWLIST`) with connect-time IP validation (`SocketsHttpHandler.ConnectCallback`), bypassing `LibMatrix`'s unvalidated resolver. | Accepted | 2026 |
| 0004 | Encrypt ASP.NET Core Data Protection keys on disk using PBKDF2-SHA256 + AES-256-GCM (`AesXmlEncryptor`/`AesXmlDecryptor`) keyed by `DP_PASSPHRASE` with no external database. | Accepted | 2026 |
| 0005 | Stream protected media via `MatrixGatewayBase.OpenMediaAsync` (`SendUnhandledAsync` + `ResponseOwningStream`), validating session and media existence before `304` and relaying upstream `206`/`416` byte ranges directly. | Accepted | 2026 |
| 0006 | Treat the Synapse Admin API as the contract for every homeserver: the UI and services follow Synapse only and don't vary by server. Each server type gets its own gateway class. `SynapseAdminGateway` (formerly `SynapseCompatibleAdminGateway`; unrelated to the SDK-based class removed in #397) implements the contract and also serves a server of unknown brand that answers the admin API. `TuwunelAdminGateway` derives from it and overrides only the methods where Tuwunel deviates, either matching Synapse's result or throwing `OperationNotSupportedByHomeserverException` (a `NotSupportedException`). `MatrixAuthGateway` picks the class after the probe. Inheritance rather than a decorator, because a decorator would forward every `IMatrixGateway` member to change a few. | Accepted | 2026-11-24 |
| 0007 | Move the gateway layer into its own class library, `src/SynapseAdmin.Gateways`, in the same repository and solution, with its folders and namespaces unchanged (the moved files are pure renames). The library is a Synapse compatibility gateway (ADR 0006, `TuwunelAdminGateway` and the brand probe included); it doesn't decide where it may connect (the app's `HomeserverDestinationPolicy` does, through `IHomeserverDestinationPolicy`); only it knows `LibMatrix` and `ArcaneLibs`; it needs no ASP.NET Core host; its tests get a project of their own. Rejected: a separate repository (no consumer yet, and every feature changes gateway and app together), an ASP.NET Core framework reference in the library, the policy implementation in the library, and an app-side `HttpClient` handler instead of the policy hook (a security redesign, not a move). Renaming the namespaces to `SynapseAdmin.Gateways.*` was deferred, and ADR 0008 did it. | Accepted | 2026-12-04 |
| 0008 | Give the gateway library namespaces and DTO names of its own (#643). Every gateway type lives under `SynapseAdmin.Gateways`, in the app's folder layout without the former `…/Gateways` subfolders (`SynapseAdmin.Gateways.Infrastructure`, `.Interfaces`, `.Models.Requests`, …), so no namespace spans the app and the gateway; the gateway tests use `SynapseAdmin.Gateways.Tests`, the shared test support `SynapseAdmin.TestSupport`. Every wire DTO is named for what it holds, without a prefix, since its namespace already says it is the gateway's: a leading `SynapseAdmin` or `Synapse` goes (`SynapseAdminRoomMemberListResult` → `RoomMemberListResponse`, `SynapseVersionResponse` → `VersionResponse`). Every response body ends in `Response`: the 11 list DTOs that had taken `…Result` from `LibMatrix`'s names (`SynapseAdminRoomListResult` → `RoomListResponse`, `SynapseAdminUserMediaResult` → `UserMediaResponse`) follow the rest, because a result in the app is an operation's outcome (`OperationResult`), and the two suffixes didn't mark any difference. Nested DTOs don't repeat their outer type's name (`RoomListResponse.Room`, `UserListResponse.User`; `RegistrationTokenListResponse.RegistrationToken` and `DestinationListResponse.FederationDestination`, because `Token` and `Destination` are property names there). The two names `LibMatrix` also uses get names of their own: `LoginResponse` → `AccessTokenResponse` (password login and the shadow login both answer with an access token) and `MatrixEventResponse` → `StateEventResponse` (only room state uses it). `SynapseAdminEvent`, which would have become the generic `Event`, is `RoomEvent`. This ends the 15 name clashes with `LibMatrix` types. `GatewayNamingTests` keeps the namespace rule, the prefix and suffix rules and the distance from SDK names; `AppBoundaryTests` checks that no app type has a gateway type's name, because in a file of the app's namespace the app's type would win without a warning. Rejected: keeping the folders (`SynapseAdmin.Gateways.Infrastructure.Gateways`), a library layout with the public API in the root namespace (every placement rule would change), the prefixes `SynapseGateway` (longer names), `Synapse` (wrong for the Client-Server DTOs, and close to `LibMatrix`'s own `Synapse…` types) and `Matrix` for the Client-Server DTOs (`LibMatrix`'s naming space; the API behind a read is the gateway's choice, not the app's), the prefix `Gateway` (implemented first and dropped before the merge: a prefix that repeats the namespace isn't .NET's naming convention, and since the app can't compile against `LibMatrix`, clashes matter only inside the gateway, where two remained), a suffix such as `Dto` (the names already end in `Response` or `Request`), keeping `…Result` for list reads (several lists already ended in `…Response`), and other corrected names. Log categories of gateway classes carry the new namespaces. | Accepted | 2026-12-08 |

## 10. Technical Debt & Risks

| Item | Impact | Mitigation / plan |
|---|---|---|
| Post-login `LibMatrix` `HttpClient` lacks connect-time IP re-checking | Unauthenticated discovery/login enforces `SocketsHttpHandler.ConnectCallback`, but post-login requests pass validated `WellKnownUris` to `LibMatrix`'s static `MatrixHttpClient` without socket-level DNS-rebinding checks. | Entry/delegated URLs are policy-checked prior to login; full post-login enforcement would require injecting a custom `HttpMessageHandler` into `LibMatrix`. |
| In-memory state limits horizontal scaling | `MemoryLoginRateLimitStore`, `SessionBridgeService`, gateway cache, and `RoomService` caches are process-local by default. | Configure sticky sessions and shared `/app/keys` across replicas, and register a distributed `ILoginRateLimitStore` if scaling horizontally (`README.md`). |
| Unconfigured or weak `DP_PASSPHRASE` | Missing `DP_PASSPHRASE` stores Data Protection keys unencrypted on disk; leaving the sample passphrase in `docker-compose.yml` weakens at-rest encryption; rotating it invalidates existing sessions. | Startup logs a warning when unset; document production passphrase generation and rotation impact in `README.md`. |
| Misconfigured `TRUSTED_PROXIES` behind a reverse proxy | If the proxy isn't trusted, the app sees the proxy's address instead of the client's, so every client behind it shares one login rate-limit bucket. If no client IP reaches the app at all, logins share the `"unknown"` bucket. | Trust loopback, RFC 1918, and RFC 4193 proxies by default with `ForwardLimit = 1`; log a warning when the client IP is missing; document the proxy headers and `TRUSTED_PROXIES` in `README.md`. |
| `LibMatrix` exceptions reach the app at run time | The gateway translates only the errors a caller has to tell apart into its own exceptions; other failures reach `RunGatewayCallAsync`'s general catch and the logs as `MatrixException`, `LibMatrixException` or `HttpRequestException`. Nothing in the app names or inspects them (`AppBoundaryTests`, and the app can't compile against `LibMatrix`). | Accepted on purpose (#642, closed as not planned for now). Wrapping them would change no result, because every caller treats them as an ordinary failure, and each logged failure would show the SDK's exception, which names the `errcode`, only as the inner exception. It would also leave the BCL exceptions (`HttpRequestException`, `InvalidDataException`, `JsonException`) as they are, so the SDK would still show through in non-JSON errors and media failures. Translate when a caller first has to tell an SDK error apart (a message of its own for `M_FORBIDDEN`, say): the app can't name `MatrixException`, so it needs a gateway exception then (for example a `HomeserverRequestException` with the `errcode`, a nullable HTTP status, since `MatrixException` doesn't keep it, and the original as `InnerException`). Translate in one place, not at each SDK call: an internal decorator around the `IMatrixGateway` that `MatrixAuthGateway` hands out, plus the token setup in `MatrixAuthGateway`, so that the gateways' own `M_NOT_FOUND` and rate-limit catches run first and the compiler makes every new member pass through it. |
| Manual git submodule updates | Dependabot cannot update `LibMatrix/` or `ArcaneLibs/` (`.github/dependabot.yml`), risking stale SDK dependencies. | Periodically review and update the `LibMatrix` submodule manually. |
| Coupling to undocumented Synapse / Tuwunel API quirks | Upstream changes to `next_token` types, `creation_ts` units (ms vs s across v3/v2), `avatar` naming, localpart media-stats filtering, the room list's per-brand sort direction (#541), or `from` staying an item offset on the numbered tables (#551) could break endpoints. | Isolated inside `SynapseAdminGateway`, `TuwunelAdminGateway` and mapping extensions, covered by serialization, pagination, and deduplication unit tests. |
| Tuwunel removes exhausted and expired registration tokens | Synapse keeps a token whose uses ran out or whose expiry passed and lists it as invalid; Tuwunel (1.8.1 to 2.0.0) deletes it the next time tokens are listed or checked, so it disappears from `/tokens`. | `TuwunelAdminGateway` refuses a create or update that would leave a token invalid at once (#548); a token that runs out or expires later can't be kept, so this difference is accepted. |
| Tuwunel's admin API coverage changes per release | `TuwunelAdminGateway` refuses the operations Tuwunel 2.0.0 doesn't serve or runs with different semantics (SPEC.md §10). A later release may serve one of them, which the app keeps refusing, or change one the app allows. | Re-check [Tuwunel's status page](./tuwunel-admin-api-v2.0.0.md) and the handlers of each new Tuwunel release; lifting a refusal is one deleted override with its wire test. |
| External Google Fonts CDN link (`App.razor`) | Browser requests `fonts.googleapis.com` for Roboto; air-gapped or strict-CSP environments will fall back to system fonts or log CSP violations. | Accepted for now (offline/air-gapped environments are not currently targeted); can self-host Roboto CSS/woff2 assets in `wwwroot/` later if needed. |

## 11. Glossary

| Term | Meaning |
|---|---|
| Matrix Homeserver | A federated Matrix server hosting user accounts, rooms, events, and media (e.g., Synapse, Tuwunel). |
| Synapse Admin API | Administrative HTTP endpoints under `/_synapse/admin/*` exposed by Synapse and compatible homeservers (such as Tuwunel >= 1.8.2). |
| Synapse-compatible homeserver | Any homeserver that claims to implement the Synapse Admin API. The app sees that claim at login, when `/_synapse/admin/v1/server_version` answers. The app requires Synapse 1.145.0 or Tuwunel 1.8.2 or later (SPEC.md §10), and `TuwunelAdminGateway` corrects or refuses its known differences (ADR 0006). A server whose brand the probe can't identify is treated as Synapse, with no corrections. [SPEC.md](./SPEC.md) §13 lists the risk of a deviation nobody knows about yet. |
| CS API (Client-Server API) | Standard Matrix protocol endpoints under `/_matrix/client/*` used for login, public room directory, aliases, and authenticated media downloads. |
| MXC URI | Matrix Content URI (`mxc://<server_name>/<media_id>`) identifying immutable media objects on a Matrix homeserver. |
| `.well-known` Delegation | Matrix mechanism (`/.well-known/matrix/client` and `/server`) mapping a domain name to its actual client-server and federation endpoints. |
| `LibMatrix` / `ArcaneLibs` | AGPL-3.0 Matrix SDK and utility libraries integrated as git submodules. |
| Blazor Circuit | Stateful server-side UI session maintained over SignalR in Blazor Interactive Server mode. |
| Session Bridge | `SessionBridgeService` mechanism exchanging a short-lived, single-use, antiforgery-bound key from a Blazor circuit for an HTTP authentication cookie (`POST /Auth/SignIn`). |
| Quarantine / Protect (Media) | Synapse Admin operations that block serving a media item (`quarantine`) or exempt it from automated cleanup/purging (`protect`). |
| Event Forensics | Inspection of raw, unredacted Matrix event JSON payloads by event ID (`/_synapse/admin/v1/fetch_event/{eventId}`) without room membership. |
| Data Protection Key Ring | ASP.NET Core cryptographic keys persisted in `./keys` (`/app/keys`) used to protect cookies and `ProtectedLocalStorage`. |
