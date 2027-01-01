# Testing

How the tests of SynapseAdmin.NET are organized, which test doubles to reuse, and the bUnit and MudBlazor behavior that breaks component tests. The rules every change must follow are in [AGENTS.md](../AGENTS.md) ("Testing Expectations"); this file explains how to meet them. Run the tests with `dotnet test`, a single class or method with `dotnet test --filter "FullyQualifiedName~Name"`.

## 1. Test Projects

| Project | What goes there |
|---|---|
| `tests/SynapseAdmin.Tests` | App tests: xUnit unit tests, bUnit component tests (`Components/`), app test doubles (`TestSupport/`), `WebApplicationFactory` integration tests. They reach the gateway only through its public API: `MediaRangeForwardingTests` gets its gateway from `MatrixAuthGateway`, as the app does. |
| `tests/SynapseAdmin.Gateways.Tests` | Gateway tests, any test that needs no app type: characterization tests against Kestrel fake homeservers, the capability probe, discovery and login, URL builders. It sees the gateway's internals and never references the app. |
| `tests/SynapseAdmin.Demo.Tests` | Tests of the static demo's generator that need no browser: URL mapping, the signed-in host, the sample data. What needs a browser is checked by the generator itself, on every page it saves. |
| `tests/SynapseAdmin.TestSupport` | Test doubles the app and gateway tests share: `RecordingLogger<T>`, `LoopbackServer` (a raw HTTP/1.1 server on 127.0.0.1 that records each request) and `DirectConnections`. A double only one project needs stays in that project. |

- **Proxy bypass:** each test project calls `DirectConnections.Apply()` from a `[ModuleInitializer]` (`TestSupport/TestProcessSetup`). LibMatrix's HTTP client honors `HTTP_PROXY` without bypassing loopback, so in an environment with a proxy (a sandbox's egress proxy) every request to a fake homeserver went through it and failed. A new test project does the same.
- **Characterization tests:** each result-returning service has a table-driven `*ServiceCharacterizationTests.cs`; extend it when a method changes. `SynapseAdminGatewayCharacterizationTests` is a `partial` class: put a new group of endpoints in a file of its own next to it (`…WriteOperations.cs`, `…ReadOperations.cs`, #688, #691), not in the main file.
- **Mappers:** each mapper in `Extensions/Mapping/` has a property-by-property test in `MappingExtensionsTests`, including the `null` → empty defaults.
- **Wire-level tests:** where Synapse treats an explicit `null` differently from an omitted field, assert the exact request body (`RegistrationTokenUpdateRequest`, #519). Expect both `MatrixException` and `HttpRequestException` from `ClientHttpClient` in gateway tests (AGENTS.md, "`MatrixHttpClient` Error Responses").

## 2. Test Doubles and Assertion Helpers

Reuse these instead of writing another copy (#459):

- **Localizer:** outside bUnit, `TestSupport/KeyLocalizer` (returns the key, ignores format arguments) or `FormattingKeyLocalizer` (applies `string.Format`), not a new nested class.
- **Logs:** `RecordingLogger<T>` records each call's level, template, named arguments and exception. Assert the template and the arguments, not the formatted text.
- **Time zone:** for a test that needs the user's time zone, register the real `TimeZoneService` with `TestSupport/BrowserTimeZoneJsRuntime("America/New_York")`, which reports that zone as the browser's, instead of a new JS runtime double. A zone with an offset and daylight saving time makes a conversion in UTC or the server's zone fail (`PurgeHistoryDialogTests`, `RenewAccountDialogTests`).
- **Service results:** `ResultAssert.Failure` / `Success` / `Cancelled` check a service result.
- **Failing calls:** `Stub.Fault(method, error)` makes a stubbed method return a task of its own return type faulted with `error`, as a failing async gateway call does.
- **`DetailPageTestBase` helpers (bUnit):**
  - `AssertPreviewShown` checks the media preview dialog call.
  - `CancelDialogs()` closes every shown dialog as cancelled.
  - `AssertDialogOptions(options…)` checks the options of every shown dialog in order.
  - `Make<TResult>(kind)` builds a success without data, a failure or a silent cancellation (`"success"`, `"failure"`, `"cancelled"`).
  - `WithData<T>(result, data)` copies a result's outcome into an `OperationResult<T>`, for a stub method that returns data while the test shares one result between several actions.
  - `AssertSnackbars(results)` checks that exactly these results were shown, in order.
  - `InvokeHandler(cut, "Name", …)` and `GetField<T>(instance, "name")` reach private members by name (see §4).

## 3. bUnit Component Tests

### Base class and setup

- Tests in `tests/SynapseAdmin.Tests/Components/` extend `DetailPageTestBase` (MudBlazor + localization + recording `Stub` `DispatchProxy` doubles).
- Any class deriving from `BunitContext` must implement `IAsyncLifetime`: MudBlazor's services are async-disposable only.
- Keep tests culture-independent, because they may run under `de_DE`: build expected strings through `IStringLocalizer<SharedResources>` and compare against `WebUtility.HtmlDecode(cut.Markup)` (Blazor leaves non-ASCII characters such as `ä` unescaped). Never hard-code English strings.
- `TestSupport/BunitDefaults` raises bUnit's `DefaultWaitTimeout` from 1 s to 10 s for the whole test assembly, because the 1 s default made `WaitFor…` checks time out under full-suite load on slow hardware. Don't pass a shorter timeout to a wait.

### Waiting and timing

- **Work that doesn't re-render:** `WaitForAssertion` re-checks only after a render. For background loops or failed polls, record state inside the stub or await a `TaskCompletionSource`, or release a `SemaphoreSlim` in the stub and await it with a bound. A `StatusPoller` check runs on a thread-pool thread (`UserDetailsRedactionTests`, `RoomDetailsJumpToDateTests`, #641).
- **Synchronous `Click()`:** it doesn't wait for the handler (it is `_ = ClickAsync(…)`). While the renderer's dispatcher is busy, the handler runs later, so wait for the click's effect (the request a stub records, a tab marked active) before reading it (`RoomDetailsSpaceChildrenTests`, #638).
- **Late answers that must change nothing:** don't wait with `WaitForAssertion`, which passes before the answer arrives. Click with `ClickAsync` and, after releasing the answer, await the click's task (bounded with `.WaitAsync`), then assert (`EventReportDetailsTests`).
- **Unanswered confirmations:** a test that awaits a handler which opens a confirmation hangs the whole run, instead of failing, if a regression shows a confirmation that nothing answers. Bound such an `await` with `.WaitAsync(TimeSpan.FromSeconds(10))` (`UserDevicesPanelTests`).
- **`InvokeHandler` without a render:** `DetailPageTestBase.InvokeHandler` calls a handler without the render that follows a real click, so markup changed only by the handler may not update. Render before asserting on it: `cut.Render(p => p.Add(x => x.RoomId, id))`, with the same parameters, re-runs nothing on the detail pages (`RoomDetailsBlockTests`).
- **Disposal errors:** `DisposeComponentsAsync()` swallows exceptions from a component's `DisposeAsync`. To see them, call `cut.InvokeAsync(async () => await cut.Instance.DisposeAsync())`.

### JS interop

- bUnit rejects `JSInterop.Setup<IJSObjectReference>("import", …)`, and its module references never fail on disposal. To simulate failing JS objects, register your own `IJSRuntime` (`JsDisposalTests`).

### Dialogs

- The base class's `IDialogService` stub records `ShowAsync<TDialog>`'s arguments (title, parameters, options) but not the dialog type, so tell dialogs apart by their title (`UserDetailsPasswordTests`).
- A stub `IMudDialogInstance` renders no dialog content. To test a dialog's form or buttons, register MudBlazor's real `DialogService` over the base class's stub, render a `MudDialogProvider` and open the dialog with `ShowAsync<TDialog>` (`DialogSnackbarTests`, `RoomAliasesDialogSnackbarTests`).
- `MudDialog` renders `TitleContent` outside the dialog component's own markup, so read a dialog's title from the rendered `MudDialogProvider` (`RedactUserEventsDialogTests`).
- A `MudForm` with a `Required` field keeps a submit button bound to its `IsValid` disabled until the input is validated, which shows only after the next render. Wait for the button to be enabled before clicking it, or the click does nothing and an awaited `IDialogReference.Result` never completes (`ResetPasswordDialogTests`).

### MudBlazor inputs

- A `MudTextField` with `Immediate="true"` handles only `oninput`, so enter text with `.Input(value)`; `.Change(value)` throws `MissingEventHandlerException`.
- A `MudRadio` handles only `onclick`, so choose it with `.Click()`; `.Change()` throws `MissingEventHandlerException`.
- A `MudSelect` opens its items in a popover that bUnit doesn't render, so choose an item with `cut.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(value))`, finding the select by its `Label` (`RoomListFilterTests`).
- Set a `MudDatePicker` or `MudTimePicker` the same way, through `DateChanged` or `TimeChanged` (`RoomDetailsJumpToDateTests`, `PurgeHistoryDialogTests`).
- A `MudNumericField` with `Min` raises a lower value to `Min` as it is typed, so a test of the minimum sees the corrected value, not a disabled button.

### MudBlazor markup and tables

- Assert that digits or short hex-like strings are absent in the rendered text (`string.Concat(cut.Nodes.Select(n => n.TextContent))`), not in `cut.Markup`: MudBlazor gives elements random GUID ids, so `DoesNotContain("1970", cut.Markup)` fails now and then (`UserCreationDateTests`).

- A `MudListItem` renders its content in a `<p>`, which the HTML parser closes before a `<div>` such as a `MudChip`. Find chips from `.Closest(".mud-list-item")`, not from the label's parent element (`LockedUserTests`).
- `MudSimpleTable` puts its `Class` on a wrapper `div`, not on the `table`, so select its rows with `.my-class tbody tr` (`EventForensicsContextTests`).
- `MudTable.NavigateTo(page)` loads the page itself when the table has `ServerData`, so don't call `ReloadServerData()` after it: that sends a second request (`Rooms.ReloadFromFirstPage`).

## 4. Tests Bound to Private Names

Many tests reach private component members by name: `DetailPageTestBase.InvokeHandler(cut, "Name", …)` and `GetField<T>(instance, "name")`, and direct `GetMethod` / `GetProperty` / `GetField` calls, in more than 20 test files. Renaming or removing such a member still compiles, but those tests fail at run time. The rule is in AGENTS.md ("Tests Bound to Private Names"); §0 of the [archived refactor plan](./archive/2026-11-refactor-plan.md#0-snapshot) lists the names known when the refactor ended.
