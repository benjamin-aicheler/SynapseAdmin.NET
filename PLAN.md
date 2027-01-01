# Implementation Plan: Static Demo on GitHub Pages

| Field | Value |
|---|---|
| **Status** | In Progress (approved 2027-01-01) |
| **Spec** | [SPEC.md](./docs/SPEC.md) FR-15, AC-35 |
| **Issue / Branch** | #740 / `ai/feature/issue-740-static-demo` |
| **Author(s)** | Benjamin Aicheler, Claude |
| **Created** | 2027-01-01 |

## 1. Summary of Approach

A new console project, `demo/SynapseAdmin.Demo`, starts the real app in-process with `WebApplicationFactory<Program>` and replaces a few services: the session is always signed in, and its `IMatrixGateway` returns invented sample data. A headless Chromium (Playwright) opens each page and waits until its data is shown. The tool then turns the rendered page into a static one (no Blazor connection, relative links, disabled controls, demo banner) and writes the site to a folder. A GitHub Actions workflow runs the tool and publishes the folder to GitHub Pages. Nothing under `src/` changes.

## 2. Current State Analysis

| Area / file | Current behaviour | Required change |
|---|---|---|
| `Components/App.razor` | Interactive Server with `prerender: false`, so a plain HTTP request returns an empty shell | None: a real browser renders the page and the result is saved |
| `IMatrixSessionService` | Holds the `Gateway` every service uses | Demo implementation that is always logged in |
| `MatrixAuthenticationStateProvider` | Reads the session from the browser's storage; `Program.cs` casts it for `IMatrixAuthStateService` | Demo subclass that overrides `GetAuthenticationStateAsync`, so the cast still works |
| `NavMenu.CheckSessionSync` | Starts the cookie bridge when the HTTP user isn't signed in | Demo authentication scheme that signs in every request, so the bridge never starts and `/Media/*` works |
| `IMatrixGateway` | Implemented by the gateway project | Demo implementation with sample data |
| `RoomDetails`, `UserDetails` | `MudTabs`; only the active tab's content is in the page | Save one page per tab and turn the tab headers into links |
| Links such as `/rooms/{id}` and `/event-forensics?eventId=…` | Root-relative, with characters or query strings a static host can't map | Rewrite to short, prepared folder names |
| `github-pages` environment | Only `main` may deploy | Also allow tags `v*` (repository setting, §7) |

## 3. Alternatives Considered

| Option | Pros | Cons | Decision |
|---|---|---|---|
| A: Snapshot of the real app | Real UI, regenerated per release, no change in `src/` | Not interactive; needs a browser to generate | ✅ chosen |
| B: Hand-written HTML mock-up | No tooling | A second UI to maintain, drifts from the app | ❌ rejected |
| C: Blazor WebAssembly demo | Fully interactive | Components must move to a library, server-only parts need replacements | ❌ rejected |
| D: Demo switch in the app itself | Simple to start | Ships a login bypass in the production image | ❌ rejected |
| E: Fake homeserver over HTTP instead of a fake gateway | Also covers the real gateway | Much more wire-level sample data for the same pages | ❌ rejected |

## 4. Technical Design

### Components affected

New, all in `demo/SynapseAdmin.Demo/`:

- **Host:** `DemoAppFactory` (`WebApplicationFactory<Program>` on a local Kestrel port) with the demo session service, authentication state provider and authentication scheme.
- **Sample data:** `DemoMatrixGateway` and its data: about 25 users and 15 rooms (one space, one encrypted, one blocked), messages, media, event reports, registration tokens, federation destinations (some failing) and devices. Every write operation throws, because the demo never calls one.
- **Snapshot:** `SitePlan` (which pages and tabs, and their folder names), `PageCapture` (Playwright) and `StaticPageRewriter` (HTML changes).
- **Static assets:** the app's CSS and icons, generated sample images, a small demo stylesheet with the banner, and a small script that opens and closes the menu.

What the rewriter does to each page:

1. Removes the Blazor and MudBlazor scripts, the import map and the reconnect dialog.
2. Makes links and asset paths relative, so the site works under `/SynapseAdmin.NET/`.
3. Disables each button and input, and each link without a prepared page.
4. Adds the banner.
5. Removes the Google Fonts link, so the demo makes no third-party requests and uses the system's sans-serif font.

### Data model changes

None.

### API / interface changes

None in the app. The project joins `SynapseAdmin.NET.slnx`, so a new `IMatrixGateway` member has to be added to the demo gateway too, or the build fails. This keeps the demo in step with the app.

### Configuration / feature flags

None. There is deliberately no demo switch in the app.

### New dependencies (approved)

- `Microsoft.Playwright`, and `Microsoft.AspNetCore.Mvc.Testing` (already used by the tests), in the demo project only. Neither ships with the app, so THIRD-PARTY-NOTICES.md doesn't change.

## 5. Implementation Steps

### Phase 1: Demo host

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 1.1 | Create the project, add it to the solution, and add `demo/` to `.dockerignore` | `demo/SynapseAdmin.Demo`, `SynapseAdmin.NET.slnx`, `.dockerignore` | `dotnet build`; the app's publish output has no demo files |
| 1.2 | Always-signed-in session and sample data | `DemoAppFactory`, `DemoMatrixGateway` | The dashboard opens in a browser without a login |
| 1.3 | Sample data for the remaining pages | Sample data | Each page shows data and no error |

### Phase 2: Static site

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 2.1 | Capture and rewrite one page (spike: dashboard), including its look without the MudBlazor script | `PageCapture`, `StaticPageRewriter` | The saved page looks like the app from a plain file server under `/SynapseAdmin.NET/` |
| 2.2 | All pages, tabs and links | `SitePlan` | Site check (2.3) passes |
| 2.3 | Site check that fails the run on a missing link target, an error or loading state, or a third-party request | Snapshot tool | Fails on a deliberately broken page |
| 2.4 | Menu on small screens | Demo script and stylesheet | Checked at phone and desktop width |

### Phase 3: Publishing and documentation

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 3.1 | Workflow: runs on a published release and by hand; actions pinned to commit SHAs, `timeout-minutes`, `persist-credentials: false`, and `pages: write` and `id-token: write` only on the deploy job | `.github/workflows/demo-pages.yml` | Started by hand on `main` after the merge |
| 3.2 | Dependabot entry for the demo project | `.github/dependabot.yml` | Reviewed in the PR |
| 3.3 | Documentation: demo link, project structure, deployment, tests, `[Planned]` tags | README.md, DOCKERHUB.md, AGENTS.md, ARCHITECTURE.md, TESTING.md, SPEC.md | Links work |

## 6. Testing Strategy

- **Unit tests:** `StaticPageRewriter` (scripts removed, links rewritten, controls disabled, banner present) and `SitePlan` (unique folder names), in a new `tests/SynapseAdmin.Demo.Tests`. They need no browser, so `dotnet test` in the `build` job stays fast.
- **Integration tests:** the demo host serves `/` without redirecting to the login; the existing tests cover the unchanged app.
- **Site check (2.3):** runs with each generation and covers AC-35's pages, links and third-party requests.
- **Manual:** look through the site locally at phone and desktop width before the first publication.
- **Test data:** invented only, `example.org` and documentation IP ranges.
- **Mapping to acceptance criteria:** AC-35 pages, links → 2.3; disabled controls, banner → `StaticPageRewriter` tests; separation → 1.1.

## 7. Rollout & Rollback

- **Deployment approach:** merge, start the workflow by hand once, check the site, then add the link to README.md and DOCKERHUB.md. Later releases publish on their own.
- **Repository setting (by the owner):** under Settings → Environments → `github-pages`, add the tag rule `v*`. Without it, GitHub refuses the deployment of a release; starting the workflow by hand on `main` works either way.
- **Rollback plan:** unpublish the site under Settings → Pages, or publish an earlier tag again. The app isn't affected.
- **Monitoring after release:** the workflow's result.

## 8. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| Some MudBlazor parts look wrong without their script | Spike in step 2.1 before the remaining pages |
| A page is saved before its data is shown | Wait for an element expected on that page; the site check fails on a loading state |
| Each new gateway method also needs demo code | Accepted: usually one line, and the build points to it |
| Visitors take the demo for a real server | Banner on every page, `example.org` names |
| Chromium doesn't run on the Raspberry Pi (ARM64) used for development | Checked in step 2.1; otherwise the site is generated in CI and reviewed as a build artifact |

## 9. Open Questions

None. Decided on 2027-01-01: `Microsoft.Playwright` in the demo project, the workflow `demo-pages.yml` and the Dependabot entry are approved; the demo is published with each release; it uses the system font.

## 10. Progress Notes

| Date | Note |
|---|---|
| 2027-01-01 | Draft written. The `github-pages` environment allows only `main` to deploy (§7). |
| 2027-01-01 | The pages are rewritten by a script in the browser (`snapshot.js`) instead of a C# `StaticPageRewriter`, which would have needed an HTML parser as another dependency. The site check covers what its unit tests would have: every page is opened and inspected. |
| 2027-01-01 | The pages are found by following the links from the dashboard, so `SitePlan` became `SitePaths`, which only maps URLs to folders. Every user and room with a link gets a page (22 users, 12 rooms). |
| 2027-01-01 | Chromium runs on the Raspberry Pi; the full site takes about 3 minutes there. Added `--quick` (one page of each kind) and `check`. |
