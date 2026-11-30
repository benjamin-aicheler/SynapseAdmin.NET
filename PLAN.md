# Implementation Plan: Retry temporary room gallery metadata failures

| Field | Value |
|---|---|
| **Status** | In Progress |
| **Spec** | [SPEC.md](./SPEC.md) FR-6, AC-10, §10 "Gallery filters and unknown metadata" |
| **Issue / Branch** | #623 / `ai/bugfix/issue-623-gallery-metadata-retry` |
| **Author(s)** | Benjamin Aicheler, Claude |
| **Created** | 2026-11-30 |
| **Last updated** | 2026-11-30 |

## 1. Summary of Approach

Today the gallery can't tell a failed metadata lookup from a lookup that found nothing. It marks both as looked up, so a type filter or a file-name search hides an item whose lookup failed and never asks for it again. The fix adds a third outcome to the lookup, besides metadata found and none found: the lookup failed and may succeed later. It has three layers:

1. The gateway returns `null` for media the homeserver doesn't know (`404 M_NOT_FOUND`), the only answer that means "no metadata".
2. `RoomService` flags each item whose lookup failed.
3. The gallery hides and counts those items for the current filter pass, looks them up again once on the next filter change, and offers a Retry button.

## 2. Current State Analysis

| Area / file | Current behaviour | Required change |
|---|---|---|
| `SynapseAdminGateway.GetMediaMetadataAsync(serverName, mediaId)` (`:646`) | `GetFromJsonAsync`, no error handling: a `404 M_NOT_FOUND` throws `MatrixException`, like a `503`. | Catch `MatrixException` with `M_NOT_FOUND` and return `null`, as `GetUserDetailsAsync` does. `M_UNRECOGNIZED`, a bare `404` and every other error still throw. |
| `RoomService.GetMediaMetadataBatchAsync` (`:180–216`) | Catches every per-item exception (`OperationCanceledException` silently, others at `Debug`) and returns the item without metadata, exactly like a `null` result. | Set `MetadataLookupFailed = true` on the item when the lookup throws, except `OperationNotSupportedByHomeserverException` (a refusal won't change on retry). Logging stays as it is. |
| `RoomMediaItemViewModel` (`Models/ViewModels/RoomDetailViewModel.cs:53`) | Metadata fields only. | New `bool MetadataLookupFailed`. `CopyMetadataFrom` doesn't copy it (it describes the lookup, not the media). |
| `RoomGalleryGrid.LookUpMetadataAsync` (`:332–355`) | Adds every requested URI to `_loadedMetadataMxcs`. | Adds only the URIs whose result isn't flagged. Flagged ones go into a new `_failedMetadataMxcs` (ordinal). |
| `RoomGalleryGrid.Classify` (`:199–228`) | An item that a filter needs metadata for is `Unknown` until looked up, then `NoMatch`, `UnknownType` or `Match`. | New outcome `LookupFailed`. Where the result would be `Unknown` and the URI is in `_failedMetadataMxcs`, return `LookupFailed`. `ClassifyKnownItems` moves the cursor past it and hides it, as it does for `UnknownType`, so one load never asks for the same item twice. |
| `RoomGalleryGrid.ApplyFiltersAndResetDisplay` / `LoadRoomMedia` | Reset the filter pass; `LoadRoomMedia` clears `_loadedMetadataMxcs`. | Both also clear `_failedMetadataMxcs`, so the next pass looks the failed items up once more. |
| `RoomGalleryGrid.razor` (`:167–170`) | Note "{0} items of unknown type are not shown". | A second note below it, "The metadata of {0} items could not be loaded", with a **Retry** button. Shown when `_failedMetadataMxcs.Count > 0`, also without a filter (the items then show without a name or type). |
| `MediaService.GetMediaMetadataAsync` / `MediaController` Download and Preview | An unknown remote media ID throws in the gateway, and the service logs it at `Error` and returns `ErrorFetchingMedia`. | No code change. The service already turns `null` into `ErrorFetchingMedia` without a log (`NullGatewayResult_FailsWithOperationKey_WithoutLogging`). The only effect is one `Error` log line fewer for media the homeserver doesn't know. The controller already ignores a failed metadata read. |
| `RoomDetails.LoadMediaPage` (the media tables) | Looks each table page up again on every load. | None. The flag is ignored. |

Checked against the servers' handlers on 2026-11-30: Synapse's `QueryMediaById` (v1.145.0) raises `NotFoundError("Unknown media")`, and Tuwunel's `admin_query_media_route` (v1.8.2 and v2.0.0) answers `err!(Request(NotFound("Unknown media")))`. Both are `404 M_NOT_FOUND`, for unknown local media and for uncached remote media. No `TuwunelAdminGateway` override is needed.

## 3. Alternatives Considered

| Option | Pros | Cons | Decision |
|---|---|---|---|
| A: Flag on `RoomMediaItemViewModel` | `IRoomService` keeps its signature, so the ~12 bUnit stubs of `GetMediaMetadataBatchAsync` stay as they are. The flag sits on the item it describes. | A view model field that describes the lookup, not the media. | ✅ chosen |
| B: New result type (`Items` + `FailedMxcs`) | Cleaner separation. | Interface change and edits to every stub, with no change in behavior. | ❌ rejected |
| C: Treat every exception as retryable, without the gateway change | Smallest change. | Uncached remote media (`404`) is then retried on every filter change. That breaks the issue's second acceptance criterion and multiplies requests in rooms with much remote media. | ❌ rejected |
| D: Retry automatically within the same load (backoff) | No admin action needed. | Requests during an outage; needs timers. Contradicts "no loop". | ❌ rejected |
| E: Retry only on a filter change (no button) | No new strings. | Hidden items are invisible, and a retry by toggling filters isn't discoverable. | ❌ rejected (recommended and agreed in chat) |

## 4. Technical Design

### Components affected

- `Infrastructure/Gateways/SynapseAdminGateway.cs`: `GetMediaMetadataAsync(serverName, mediaId)` returns `null` for `M_NOT_FOUND`, with a doc comment naming the servers checked.
- `Models/ViewModels/RoomDetailViewModel.cs`: `RoomMediaItemViewModel.MetadataLookupFailed`.
- `Services/RoomService.cs`: `GetMediaMetadataBatchAsync` sets the flag.
- `Components/Shared/RoomGalleryGrid.razor(.cs)`: `_failedMetadataMxcs`, `FilterMatch.LookupFailed`, the note, `RetryFailedLookups()`.
- `Resources/SharedResources{,.de,.fr}.resx`: `GalleryLookupFailed` ("The metadata of {0} items could not be loaded" / "Die Metadaten von {0} Elementen konnten nicht geladen werden" / "Les métadonnées de {0} éléments n'ont pas pu être chargées") and `Retry` ("Retry" / "Erneut versuchen" / "Réessayer").

### Retry rules (bounded, no loop)

- An item is looked up at most once per filter pass. A pass starts with `LoadRoomMedia`, a filter or search change, or Retry.
- A failed item stays hidden by a search or type filter for the rest of the pass and counts toward the note, not toward "unknown type".
- Failed items take part in the per-load limit like any lookup: `MaxLookupBatchesPerLoad` (5 × 20) is unchanged, and "Check more" continues with unchecked items, never with failed ones.
- `RetryFailedLookups()` clears `_failedMetadataMxcs`, then calls `ApplyFiltersAndResetDisplay()` and `LoadNextBatch()`, the same path a filter change takes. The display restarts at the top, which is acceptable for an explicit action.
- Without a filter, a failed item stays displayed (generic file icon, URI as name). Retry looks up the shown items again, because they aren't in `_loadedMetadataMxcs`.
- A lookup that found nothing (`null`, item not flagged) counts as looked up for the session's gallery, as today. It is never retried.
- A whole batch that fails (`!metaResult.Success`, for example no session) keeps today's handling: a snackbar, the load stops, and the next scroll retries.

### Data model changes

None (no storage). A new view model property.

### API / interface changes

None. `IRoomService` and `IMatrixGateway` keep their signatures. The gateway's `null` now also covers `M_NOT_FOUND`; its XML doc says so.

### Configuration / feature flags

- None. The limits stay named constants (AGENTS.md, Tuning Values).

## 5. Implementation Steps

### Phase 0: Spec

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 0.1 | Extend SPEC.md §10 "Gallery filters and unknown metadata" and AC-10 with the failed-lookup behavior, tagged `[Planned]`. Add a decision log entry. | `SPEC.md` | Review |

### Phase 1: Gateway and service

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 1.1 | Wire-level tests: `M_NOT_FOUND` returns `null`. `M_UNRECOGNIZED` (404, 405), a bare 404 and a 503 throw. Then the gateway change. | `SynapseAdminGatewayCharacterizationTests`, `SynapseAdminGateway.cs` | New tests red, then green |
| 1.2 | Add `MetadataLookupFailed`. Service tests: a thrown lookup (`InvalidOperationException`, `HttpRequestException`) flags the item and logs at `Debug` as before. An inner `TaskCanceledException` (HTTP timeout) flags it without a log. `null` doesn't flag it. A refusal doesn't flag it. Then the service change. | `RoomDetailViewModel.cs`, `RoomService.cs`, `RoomServiceCharacterizationTests`, `RoomMediaDeduplicationTests` | `dotnet test --filter "FullyQualifiedName~RoomService\|FullyQualifiedName~RoomMedia"` |
| 1.3 | Check that `CopyMetadataFrom` leaves the flag alone (extend `RoomMediaMetadataCopyTests`). | tests | green |

### Phase 2: Gallery

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 2.1 | bUnit tests first (new `RoomGalleryMetadataRetryTests`, stubbed `IRoomService` that answers per call), see §6. | `tests/.../Components/` | red |
| 2.2 | `_failedMetadataMxcs`, `FilterMatch.LookupFailed`, `LookUpMetadataAsync` split, clear on pass reset. | `RoomGalleryGrid.razor.cs` | 2.1 tests for filter-change retry green; existing gallery tests green |
| 2.3 | Note and Retry button, `RetryFailedLookups()`, three resx files. | `RoomGalleryGrid.razor(.cs)`, `SharedResources*.resx` | Remaining 2.1 tests green |

### Phase 3: Docs and wrap-up

| # | Step | Files / modules | Verification |
|---|---|---|---|
| 3.1 | Finalize the `[Planned]` SPEC text. AGENTS.md Known Pitfall "Room Gallery Filters Need Metadata": failed lookups go to `_failedMetadataMxcs`, not `_loadedMetadataMxcs`; the metadata read returns `null` only for `M_NOT_FOUND`. | `SPEC.md`, `AGENTS.md` | Review |
| 3.2 | Reset PLAN.md and TODO.md. `dotnet build`, `dotnet test`, PR `Resolves #623`. | — | Both pass |

## 6. Testing Strategy

- **Gateway (wire level):** `GetMediaMetadata_UnknownMedia_ReturnsNull` (`404 M_NOT_FOUND`), and `GetMediaMetadata_OtherErrors_Throw` for `404/405 M_UNRECOGNIZED`, a bare `404` and a `503`, following `GetUserDetails_UnknownUser_ReturnsNull` / `_MissingEndpoint_Throws`.
- **Service:** the flag for each outcome (exception, timeout, `null`, refusal, success). Existing `MetadataBatch_ItemFails_ReturnsItUnhydrated_AndLogsAtDebug` gains the flag assertion; the log assertion stays.
- **bUnit (`RoomGalleryMetadataRetryTests`)**, all asserting the visible cards and the per-URI call count from the stub's recorded calls:
  1. Unfiltered first page: item X's lookup fails, then succeeds as `image/png`. After selecting Images, X is shown and was requested exactly twice. *(Issue AC 1 and 4, the issue's probe scenario)*
  2. Item Y found nothing (`null`, not flagged). After Images → Videos → All → Images, Y was requested once, and the "unknown type" note shows. *(Issue AC 2)*
  3. Under Images, X's lookup fails. X is hidden, the failure note shows a count of 1 and no "unknown type" note. Clicking Retry requests X once more, and once it succeeds X is shown and the note is gone.
  4. Persistent failure: each Retry click makes exactly one more request for X. After the click's task completes, no further calls arrive (awaited click, no `WaitForAssertion`, see AGENTS.md bUnit pitfalls).
  5. 120 items under Images, every lookup failing: one load makes at most 5 batch calls and then offers "Check more". "Check more" requests items 101–120, not the failed ones. *(Issue AC 3)*
  - Expected strings are built through `IStringLocalizer<SharedResources>`, compared against `WebUtility.HtmlDecode(cut.Markup)`.
- **Regression:** `RoomGalleryFilterHydrationTests` (AC-10), `RoomGalleryMetadataHydrationTests`, `RoomGalleryDuplicateMediaTests`, `MediaServiceCharacterizationTests`, `MediaControllerConditionalTests` unchanged and green.
- **Manual:** On a Synapse test server, a room with cached and uncached remote media. Stop the homeserver briefly while the gallery loads, then switch to Images: the items appear. Uncached remote media only increases the "unknown type" count and isn't requested again (server log).
- **Test data:** synthetic MXC URIs (`example.com`) only.

## 7. Rollout & Rollback

- **Deployment approach:** normal release. No configuration or storage.
- **Migration steps:** none.
- **Rollback plan:** revert the PR. No persisted state depends on it.
- **Monitoring after release:** `Debug` log "Failed to fetch metadata for media {Mxc}" keeps reporting failures. `Error` logs for uncached remote media in `MediaController` disappear.

## 8. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| During an outage, each search keystroke (300 ms debounce) or filter change retries up to 100 failed lookups. | Same bound as unchecked items today (5 × 20 per load). Items found to have no metadata are never retried. |
| A proxy that answers a bare `404` for `/_synapse/admin/…` now makes every item retryable instead of "unknown type". | Deliberate: a bare 404 doesn't say the media is unknown (same rule as `GetUserDetailsAsync`). The result is retries per pass, never a wrong "no metadata". |
| `null` for `M_NOT_FOUND` changes what other callers see. | Only `MediaService` (already handles `null` as a failure without logging) and `RoomService` call it. The characterization tests cover both. |
| Tests reach private gallery members by name (AGENTS.md, Tests Bound to Private Names). | Only add members. Keep `_loadedMetadataMxcs`, `Classify`, `LookUpMetadataAsync` and the filter literals. |

## 9. Open Questions

- [ ] None blocking. The wording of the two new strings can change in review.

## 10. Progress Notes

| Date | Note |
|---|---|
| 2026-11-30 | Checked: Synapse v1.145.0 `QueryMediaById` and Tuwunel v1.8.2 / v2.0.0 `admin_query_media_route` both answer unknown or uncached media with `404 M_NOT_FOUND`. |
