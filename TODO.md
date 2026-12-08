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

**Related:** [SPEC.md](./SPEC.md) · [PLAN.md](./PLAN.md) · [ARCHITECTURE.md](./ARCHITECTURE.md) · issue #643
**Last updated:** 2026-12-08

Every phase is one branch `ai/feature/gateway-naming-<phase>` from `feature/gateway-naming`, one commit, one PR into `feature/gateway-naming` and a review before the next phase starts ([PLAN.md](./PLAN.md) §5). The file lists of phases 3–11 come from the dry run on `main` @ 9fc2472 (PLAN.md §10): each line names a file and every change the phase makes in it, with the number of replacements. A moved or renamed file is listed as `old` → `new` (`git mv`). If `main` is merged into the integration branch before a phase, the files it changed are checked for the phase's names and added here first.

## 🔄 In Progress

- [ ] [16.2] Review of the phase 16 PR (`ai/feature/gateway-naming-ci`) – owner

## ⏭️ Next Up

### Phase 1: CI trigger for the integration branch (`ci`)

Skipped (owner's decision, 2026-12-07): the workflows stay unchanged. The phase PRs into `feature/gateway-naming` run no CI; each phase's local `dotnet build` and `dotnet test` are its check, and CI runs on the final PR into `main`.

### Phase 2: Guard tests (`guards`)

Branch `ai/feature/gateway-naming-guards`. 1 new file, +183 lines (PLAN.md §4.3).

- [x] [2.1] New `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs` (namespace `SynapseAdmin.Tests`, like the other gateway tests until phase 6) with three tests, each asserting that what it finds equals its pending list:
  - `EveryType_LivesUnderSynapseAdminGateways`, pending `PendingNamespaces` (9): `SynapseAdmin.Extensions`, `SynapseAdmin.Infrastructure.Gateways`, `SynapseAdmin.Infrastructure.Helpers`, `SynapseAdmin.Infrastructure.Serialization`, `SynapseAdmin.Interfaces`, `SynapseAdmin.Interfaces.Gateways`, `SynapseAdmin.Models`, `SynapseAdmin.Models.Requests`, `SynapseAdmin.Models.Responses`
  - `EveryDto_IsNamedForTheGateway`, pending `PendingDtoNames` (72): the old names of the rename tables in phases 7–11
  - `NoPublicType_SharesANameWithTheSdk`, pending `PendingSdkClashes` (15): `LoginResponse`, `MatrixEventResponse`, `SynapseAdminDestinationListResult`, `SynapseAdminEventReportListResult`, `SynapseAdminRegistrationTokenCreateRequest`, `SynapseAdminRegistrationTokenListResult`, `SynapseAdminRegistrationTokenUpdateRequest`, `SynapseAdminRoomDeleteRequest`, `SynapseAdminRoomDeleteResponse`, `SynapseAdminRoomListResult`, `SynapseAdminRoomMediaListResult`, `SynapseAdminRoomMemberListResult`, `SynapseAdminRoomStateResult`, `SynapseAdminUserListResult`, `SynapseAdminUserMediaResult`
- [x] [2.2] `dotnet build`, `dotnet test` (the three tests pass on the unchanged code)
- [x] [2.3] One commit, push, PR, review

### Phase 3: DTO namespaces (`ns-dto`)

Branch `ai/feature/gateway-naming-ns-dto`. Dry run: 128 files, 155 insertions, 157 deletions.

- [x] [3.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [3.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [3.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/GenericMatrixGateway.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/HomeserverDiscoveryClient.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/MatrixAuthGateway.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/MatrixGatewayBase.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/SynapseAdminGateway.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/TuwunelAdminGateway.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IHomeserverDiscoveryClient.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IMatrixAuthGateway.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IMatrixGateway.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/EventReportListFilter.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/MatrixRoomInviteRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/MediaByteRange.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SendServerNoticeRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminAccountValidityRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminDeviceRequests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminExperimentalFeaturesRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminJoinRoomRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminLoginAsUserRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminMakeRoomAdminRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminPurgeHistoryRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminRegistrationTokenRequests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminResetPasswordRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminRoomDeleteRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminUserRedactRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminUserUpsertRequest.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/HomeserverEndpoints.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/LoginResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MatrixEventResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MatrixPublicRoomDirectoryResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MediaDownload.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/RoomStatisticsResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SendServerNoticeResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminAccountValidityResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminBackgroundUpdatesEnabledResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminBackgroundUpdatesStatusResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminDeleteMediaResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminDestinationListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventContextResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventReportDetailsResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventReportListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminExperimentalFeaturesResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminFetchEventResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminJoinRoomResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminMediaMetadataResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeHistoryResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeHistoryStatusResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeMediaCacheResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRegistrationTokenListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomBlockStatusResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteStatusListResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteStatusResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomHierarchyResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMediaListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMemberListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMessageContextResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMessagesResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomStateResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminTimestampToEventResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserDeviceListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserListResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserMediaResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserMembershipsResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserRedactResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserRedactStatusResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminWhoisResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseVersionResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/UserMediaStatisticsResponse.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Components/Pages/EventReports.razor.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Components/Pages/RoomDetails.razor.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Controllers/MediaController.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Controllers/PartialMediaResult.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/BackgroundUpdatesMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/EventContextMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/EventReportMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/FederationMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/RegistrationTokenMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/RoomMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Extensions/Mapping/UserDeviceMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (2×)
- `src/SynapseAdmin/Extensions/Mapping/UserMappingExtensions.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Interfaces/IEventReportService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Interfaces/IMediaService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Interfaces/IRoomService.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Services/EventReportService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Services/MediaService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Services/RegistrationTokenService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Services/RoomService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `src/SynapseAdmin/Services/UserDeviceService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Services/UserRedactionService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `src/SynapseAdmin/Services/UserService.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdmin.Models.Requests`, `SynapseAdmin.Models.Responses`
- `tests/SynapseAdmin.Gateways.Tests/HomeserverDiscoveryClientTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/JsonStringConverterTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayProbeTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayUrlTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/AppBoundaryTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/BackgroundUpdatesServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/Components/EventReportsFilterTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `tests/SynapseAdmin.Tests/Components/MediaMaintenanceTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomDetailsRoomDeletionTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomDetailsStaleSelectionTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomGalleryNullMediaTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/Components/ToolPageSnackbarTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/EventReportServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/FederationServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/MediaControllerConditionalTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/MediaServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/RegistrationTokenServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (2×)
- `tests/SynapseAdmin.Tests/RoomDetailsMappingTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/RoomMediaDeduplicationTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/RoomMediaMetadataCopyTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCacheKeyTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (2×)
- `tests/SynapseAdmin.Tests/SecurityInfrastructureTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/TimeZoneAndPurgeTimestampTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/UserDeviceServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (2×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/UserMediaDeletionTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/UserMediaPaginationTests.cs`: `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (1×)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `SynapseAdmin.Models.Requests` → `SynapseAdmin.Gateways.Models.Requests` (1×); `SynapseAdmin.Models.Responses` → `SynapseAdmin.Gateways.Models.Responses` (2×)

</details>

### Phase 4: Gateway and interface folders, serialization namespace (`ns-infra`)

Branch `ai/feature/gateway-naming-ns-infra`. Dry run: 77 files, 96 insertions, 99 deletions.

- [x] [4.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [4.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [4.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/GatewayConstants.cs` → `src/SynapseAdmin.Gateways/Infrastructure/GatewayConstants.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/GatewayServiceCollectionExtensions.cs` → `src/SynapseAdmin.Gateways/Infrastructure/GatewayServiceCollectionExtensions.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/GenericMatrixGateway.cs` → `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/HomeserverDiscoveryClient.cs` → `src/SynapseAdmin.Gateways/Infrastructure/HomeserverDiscoveryClient.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/MatrixAuthGateway.cs` → `src/SynapseAdmin.Gateways/Infrastructure/MatrixAuthGateway.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/MatrixGatewayBase.cs` → `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/ResponseOwningStream.cs` → `src/SynapseAdmin.Gateways/Infrastructure/ResponseOwningStream.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Serialization/JsonStringConverter.cs`: `SynapseAdmin.Infrastructure.Serialization` → `SynapseAdmin.Gateways.Infrastructure.Serialization` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/SynapseAdminGateway.cs` → `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Infrastructure.Serialization` → `SynapseAdmin.Gateways.Infrastructure.Serialization` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/Gateways/TuwunelAdminGateway.cs` → `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs` (`git mv`): `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IHomeserverDiscoveryClient.cs` → `src/SynapseAdmin.Gateways/Interfaces/IHomeserverDiscoveryClient.cs` (`git mv`): `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IMatrixAuthGateway.cs` → `src/SynapseAdmin.Gateways/Interfaces/IMatrixAuthGateway.cs` (`git mv`): `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/Gateways/IMatrixGateway.cs` → `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs` (`git mv`): `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Components/_Imports.razor`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin/Extensions/GatewayCallExtensions.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Interfaces/IMatrixSessionService.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Program.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `src/SynapseAdmin/Services/MatrixAuthenticationStateProvider.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Services/MatrixSessionService.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Services/RoomService.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Services/UserDeviceService.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Services/UserRedactionService.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `src/SynapseAdmin/Services/UserService.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Gateways.Tests/DestinationPolicyHookTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayAssemblyBoundaryTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (6×); `SynapseAdmin.Infrastructure.Serialization` → `SynapseAdmin.Gateways.Infrastructure.Serialization` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdmin.Infrastructure.Gateways`, `SynapseAdmin.Interfaces.Gateways`, `SynapseAdmin.Infrastructure.Serialization`; `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayServiceCollectionExtensionsTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GenericMatrixGatewayTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Gateways.Tests/HomeserverDiscoveryClientTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Gateways.Tests/JsonStringConverterTests.cs`: `SynapseAdmin.Infrastructure.Serialization` → `SynapseAdmin.Gateways.Infrastructure.Serialization` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayProbeTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayRateLimitTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayUrlTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Tests/AppBoundaryTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/AuthenticationStateFactoryTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/BackgroundUpdatesServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/DetailPageTestBase.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/LocalUserLinkTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/MediaMaintenanceTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomDetailsRecoveryTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomGalleryNullMediaTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/UserDetailsAccountActionsTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/UserDetailsMediaActionTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/UserDetailsPasswordTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/Components/UserDevicesPanelTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/EventReportServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/FederationServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/GatewayCallExtensionsTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/HomeserverDestinationPolicyTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×)
- `tests/SynapseAdmin.Tests/LocalMatrixIdTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/MediaControllerConditionalTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/MediaRangeForwardingTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/MediaServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/NullResultContractTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/OrdinalComparisonTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RegistrationTokenServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomDetailsMappingTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomMediaDeduplicationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomMediaMetadataCopyTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceActivePurgeTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCacheKeyTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/SecurityInfrastructureTests.cs`: `SynapseAdmin.Infrastructure.Gateways` → `SynapseAdmin.Gateways.Infrastructure` (1×); `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/SortDirectionMappingTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/TimeZoneAndPurgeTimestampTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserDeviceServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserMediaDeletionTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserMediaPaginationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `SynapseAdmin.Interfaces.Gateways` → `SynapseAdmin.Gateways.Interfaces` (1×)

</details>

### Phase 5: The formerly shared namespaces, root namespace (`ns-shared`)

Branch `ai/feature/gateway-naming-ns-shared`. Dry run: 56 files, 63 insertions, 44 deletions.

- [x] [5.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [5.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [5.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Extensions/LoggingExtensions.cs`: namespace `SynapseAdmin.Extensions` → `SynapseAdmin.Gateways.Extensions`
- `src/SynapseAdmin.Gateways/Infrastructure/GatewayServiceCollectionExtensions.cs`: `using SynapseAdmin.Interfaces;` removed (`using SynapseAdmin.Gateways.Interfaces;` already there)
- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `src/SynapseAdmin.Gateways/Infrastructure/Helpers/RoomSortKeys.cs`: namespace `SynapseAdmin.Infrastructure.Helpers` → `SynapseAdmin.Gateways.Infrastructure.Helpers`
- `src/SynapseAdmin.Gateways/Infrastructure/HomeserverDiscoveryClient.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`; `using SynapseAdmin.Interfaces;` removed (`using SynapseAdmin.Gateways.Interfaces;` already there); `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixAuthGateway.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `using SynapseAdmin.Infrastructure.Helpers;` → `using SynapseAdmin.Gateways.Infrastructure.Helpers;`; `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `src/SynapseAdmin.Gateways/Interfaces/IHomeserverDestinationPolicy.cs`: namespace `SynapseAdmin.Interfaces` → `SynapseAdmin.Gateways.Interfaces`
- `src/SynapseAdmin.Gateways/Models/HomeserverNotAllowedException.cs`: namespace `SynapseAdmin.Models` → `SynapseAdmin.Gateways.Models`
- `src/SynapseAdmin.Gateways/Models/HomeserverRateLimitedException.cs`: namespace `SynapseAdmin.Models` → `SynapseAdmin.Gateways.Models`
- `src/SynapseAdmin.Gateways/Models/OperationNotSupportedByHomeserverException.cs`: namespace `SynapseAdmin.Models` → `SynapseAdmin.Gateways.Models`
- `src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj`: `<RootNamespace>SynapseAdmin</RootNamespace>` → `SynapseAdmin.Gateways`, its ADR 0007 comment removed
- `src/SynapseAdmin/Components/Layout/NavMenu.razor.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Components/Pages/RoomDetails.razor.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Components/Pages/UserDetails.razor.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Controllers/AuthController.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Controllers/MediaController.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Extensions/GatewayCallExtensions.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `src/SynapseAdmin/Infrastructure/Security/ClientIdentityCircuitHandler.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Infrastructure/Security/HomeserverDestinationPolicy.cs`: `using SynapseAdmin.Interfaces;` → `using SynapseAdmin.Gateways.Interfaces;`; `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `src/SynapseAdmin/Program.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Services/BackgroundUpdatesService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/EventForensicsService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/EventReportService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/FederationService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/MatrixAuthenticationStateProvider.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Services/MatrixSessionService.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`; `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `src/SynapseAdmin/Services/MediaService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/RoomService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types); `using SynapseAdmin.Gateways.Infrastructure.Helpers;` next to `using SynapseAdmin.Infrastructure.Helpers;` (still needed for app types); `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `src/SynapseAdmin/Services/SessionBridgeService.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Services/ThemeService.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Services/TimeZoneService.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`
- `src/SynapseAdmin/Services/UserDeviceService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/UserRedactionService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types)
- `src/SynapseAdmin/Services/UserService.cs`: `using SynapseAdmin.Gateways.Extensions;` next to `using SynapseAdmin.Extensions;` (still needed for app types); `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Gateways.Tests/DestinationPolicyHookTests.cs`: `using SynapseAdmin.Interfaces;` → `using SynapseAdmin.Gateways.Interfaces;`; `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Gateways.Tests/GatewayAssemblyBoundaryTests.cs`: `using SynapseAdmin.Interfaces;` → `using SynapseAdmin.Gateways.Interfaces;`
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdmin.Extensions`, `SynapseAdmin.Infrastructure.Helpers`, `SynapseAdmin.Interfaces`, `SynapseAdmin.Models`
- `tests/SynapseAdmin.Gateways.Tests/GatewayServiceCollectionExtensionsTests.cs`: `using SynapseAdmin.Interfaces;` removed (`using SynapseAdmin.Gateways.Interfaces;` already there)
- `tests/SynapseAdmin.Gateways.Tests/GenericMatrixGatewayTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Gateways.Tests/HomeserverDiscoveryClientTests.cs`: `using SynapseAdmin.Interfaces;` → `using SynapseAdmin.Gateways.Interfaces;`; `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayRateLimitTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Tests/BackgroundUpdatesServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/Components/MediaMaintenanceTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/EventForensicsServiceCharacterizationTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Tests/EventReportServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/GatewayCallExtensionsTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/HomeserverDestinationPolicyTests.cs`: `using SynapseAdmin.Models;` → `using SynapseAdmin.Gateways.Models;`
- `tests/SynapseAdmin.Tests/MediaServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/SecurityInfrastructureTests.cs`: `using SynapseAdmin.Extensions;` → `using SynapseAdmin.Gateways.Extensions;`; `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/UserDeviceServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/UserRedactionServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `using SynapseAdmin.Gateways.Models;` next to `using SynapseAdmin.Models;` (still needed for app types)

Left unchanged on purpose:
- `src/SynapseAdmin.Gateways/Interfaces/IHomeserverDestinationPolicy.cs`: names a moved type of `SynapseAdmin.Models` without seeing that namespace (doc comment only)
- `src/SynapseAdmin.Gateways/Interfaces/IHomeserverDiscoveryClient.cs`: names a moved type of `SynapseAdmin.Models` without seeing that namespace (doc comment only)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixAuthGateway.cs`: names a moved type of `SynapseAdmin.Models` without seeing that namespace (doc comment only)

</details>

### Phase 6: Test namespaces (`ns-tests`)

Branch `ai/feature/gateway-naming-ns-tests`. Dry run: 34 files, 36 insertions, 24 deletions.

- [x] [6.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [6.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [6.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `tests/SynapseAdmin.Gateways.Tests/DestinationPolicyHookTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`; `SynapseAdmin.Tests.TestSupport` → `SynapseAdmin.TestSupport` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayAssemblyBoundaryTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/GatewayServiceCollectionExtensionsTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/GenericMatrixGatewayTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/HomeserverDiscoveryClientTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`; `SynapseAdmin.Tests.TestSupport` → `SynapseAdmin.TestSupport` (1×)
- `tests/SynapseAdmin.Gateways.Tests/JsonStringConverterTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayProbeTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayRateLimitTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayUrlTests.cs`: namespace `SynapseAdmin.Tests` → `SynapseAdmin.Gateways.Tests`
- `tests/SynapseAdmin.TestSupport/LoopbackServer.cs`: namespace `SynapseAdmin.Tests.TestSupport` → `SynapseAdmin.TestSupport`
- `tests/SynapseAdmin.TestSupport/RecordingLogger.cs`: namespace `SynapseAdmin.Tests.TestSupport` → `SynapseAdmin.TestSupport`
- `tests/SynapseAdmin.TestSupport/SynapseAdmin.TestSupport.csproj`: `<RootNamespace>SynapseAdmin.Tests.TestSupport</RootNamespace>` → `SynapseAdmin.TestSupport`
- `tests/SynapseAdmin.Tests/BackgroundUpdatesServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/Components/ClipboardCopyTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/Components/JsDisposalTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/Components/RoomDetailsRoomDeletionTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/Components/RoomDetailsStaleSelectionTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/Components/UserDetailsRedactionTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/EventForensicsServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/EventReportServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/FederationServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/HomeserverDestinationPolicyTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/MediaServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/RegistrationTokenServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/ThemeDiscoveryTests.cs`: `using SynapseAdmin.Tests.TestSupport;` → `using SynapseAdmin.TestSupport;`
- `tests/SynapseAdmin.Tests/UserDeviceServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/UserMediaDeletionTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/UserRedactionServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/UserRedactionServiceTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `using SynapseAdmin.TestSupport;` next to `using SynapseAdmin.Tests.TestSupport;` (still needed for the app's own doubles)

</details>

### Phase 7: DTO names: users (`dto-users`)

Branch `ai/feature/gateway-naming-dto-users`. Dry run: 35 files, 215 insertions, 234 deletions.

| Old name | New name |
|---|---|
| `SynapseAdminUserListResult` | `GatewayUserListResult` |
| `SynapseAdminUserListResultUser` | `GatewayUserListResultUser` |
| `SynapseAdminUserUpsertRequest` | `GatewayUserUpsertRequest` |
| `SynapseAdminResetPasswordRequest` | `GatewayResetPasswordRequest` |
| `SynapseAdminAccountValidityRequest` | `GatewayAccountValidityRequest` |
| `SynapseAdminAccountValidityResponse` | `GatewayAccountValidityResponse` |
| `SynapseAdminWhoisResponse` | `GatewayWhoisResponse` |
| `SynapseAdminUserDeviceListResult` | `GatewayUserDeviceListResult` |
| `SynapseAdminUserDevice` | `GatewayUserDevice` |
| `SynapseAdminDeviceUpdateRequest` | `GatewayDeviceUpdateRequest` |
| `SynapseAdminDeleteDevicesRequest` | `GatewayDeleteDevicesRequest` |
| `SynapseAdminUserMembershipsResponse` | `GatewayUserMembershipsResponse` |
| `SynapseAdminUserRedactRequest` | `GatewayUserRedactRequest` |
| `SynapseAdminUserRedactResponse` | `GatewayUserRedactResponse` |
| `SynapseAdminUserRedactStatusResponse` | `GatewayUserRedactStatusResponse` |
| `SynapseAdminLoginAsUserRequest` | `GatewayLoginAsUserRequest` |
| `SynapseAdminExperimentalFeaturesRequest` | `GatewayExperimentalFeaturesRequest` |
| `SynapseAdminExperimentalFeaturesResponse` | `GatewayExperimentalFeaturesResponse` |

- [x] [7.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [7.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [7.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (2×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (2×); `SynapseAdminLoginAsUserRequest` → `GatewayLoginAsUserRequest` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (2×); `SynapseAdminUserListResult` → `GatewayUserListResult` (6×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (4×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (2×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (2×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (2×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminAccountValidityRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayAccountValidityRequest.cs` (`git mv`): `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminDeviceRequests.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayDeviceRequests.cs` (`git mv`): `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminExperimentalFeaturesRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayExperimentalFeaturesRequest.cs` (`git mv`): `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminLoginAsUserRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayLoginAsUserRequest.cs` (`git mv`): `SynapseAdminLoginAsUserRequest` → `GatewayLoginAsUserRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminResetPasswordRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayResetPasswordRequest.cs` (`git mv`): `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminUserRedactRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayUserRedactRequest.cs` (`git mv`): `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminUserUpsertRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayUserUpsertRequest.cs` (`git mv`): `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminAccountValidityResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayAccountValidityResponse.cs` (`git mv`): `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminExperimentalFeaturesResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayExperimentalFeaturesResponse.cs` (`git mv`): `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserDeviceListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserDeviceListResult.cs` (`git mv`): `SynapseAdminUserDevice` → `GatewayUserDevice` (2×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserListResult.cs` (`git mv`): `SynapseAdminUserListResult` → `GatewayUserListResult` (1×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserMembershipsResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserMembershipsResponse.cs` (`git mv`): `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserRedactResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserRedactResponse.cs` (`git mv`): `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserRedactStatusResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserRedactStatusResponse.cs` (`git mv`): `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminWhoisResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayWhoisResponse.cs` (`git mv`): `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/UserDeviceMappingExtensions.cs`: `SynapseAdminUserDevice` → `GatewayUserDevice` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (2×)
- `src/SynapseAdmin/Extensions/Mapping/UserMappingExtensions.cs`: `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (3×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×)
- `src/SynapseAdmin/Services/UserDeviceService.cs`: `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×)
- `src/SynapseAdmin/Services/UserRedactionService.cs`: `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×)
- `src/SynapseAdmin/Services/UserService.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (1×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (6×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdminUserListResult (2×)`, `SynapseAdminUserListResultUser`, `SynapseAdminUserUpsertRequest`, `SynapseAdminResetPasswordRequest`, `SynapseAdminAccountValidityRequest`, `SynapseAdminAccountValidityResponse`, `SynapseAdminWhoisResponse`, `SynapseAdminUserDeviceListResult`, `SynapseAdminUserDevice`, `SynapseAdminDeviceUpdateRequest`, `SynapseAdminDeleteDevicesRequest`, `SynapseAdminUserMembershipsResponse`, `SynapseAdminUserRedactRequest`, `SynapseAdminUserRedactResponse`, `SynapseAdminUserRedactStatusResponse`, `SynapseAdminLoginAsUserRequest`, `SynapseAdminExperimentalFeaturesRequest`, `SynapseAdminExperimentalFeaturesResponse`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (3×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (2×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (2×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (2×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (5×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (2×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (3×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdminUserDevice` → `GatewayUserDevice` (3×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (3×); `SynapseAdminUserListResult` → `GatewayUserListResult` (4×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (4×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (2×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (3×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (4×)
- `tests/SynapseAdmin.Tests/UserDeviceServiceCharacterizationTests.cs`: `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminUserDevice` → `GatewayUserDevice` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (2×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (4×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (4×); `SynapseAdminDeleteDevicesRequest` → `GatewayDeleteDevicesRequest` (1×); `SynapseAdminDeviceUpdateRequest` → `GatewayDeviceUpdateRequest` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (3×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (4×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserDeviceListResult` → `GatewayUserDeviceListResult` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (4×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (3×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (2×); `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (1×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (1×); `SynapseAdminWhoisResponse` → `GatewayWhoisResponse` (1×)
- `tests/SynapseAdmin.Tests/UserMediaPaginationTests.cs`: `SynapseAdminUserListResult` → `GatewayUserListResult` (1×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceCharacterizationTests.cs`: `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (1×)
- `tests/SynapseAdmin.Tests/UserRedactionServiceTests.cs`: `SynapseAdminUserRedactRequest` → `GatewayUserRedactRequest` (2×); `SynapseAdminUserRedactResponse` → `GatewayUserRedactResponse` (2×); `SynapseAdminUserRedactStatusResponse` → `GatewayUserRedactStatusResponse` (1×)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `SynapseAdminAccountValidityRequest` → `GatewayAccountValidityRequest` (1×); `SynapseAdminAccountValidityResponse` → `GatewayAccountValidityResponse` (1×); `SynapseAdminExperimentalFeaturesRequest` → `GatewayExperimentalFeaturesRequest` (1×); `SynapseAdminExperimentalFeaturesResponse` → `GatewayExperimentalFeaturesResponse` (1×); `SynapseAdminResetPasswordRequest` → `GatewayResetPasswordRequest` (1×); `SynapseAdminUserListResult` → `GatewayUserListResult` (1×); `SynapseAdminUserListResultUser` → `GatewayUserListResultUser` (1×); `SynapseAdminUserMembershipsResponse` → `GatewayUserMembershipsResponse` (1×); `SynapseAdminUserUpsertRequest` → `GatewayUserUpsertRequest` (4×)

</details>

### Phase 8: DTO names: rooms (`dto-rooms`)

Branch `ai/feature/gateway-naming-dto-rooms`. Dry run: 46 files, 291 insertions, 321 deletions.

| Old name | New name |
|---|---|
| `SynapseAdminRoomListResult` | `GatewayRoomListResult` |
| `SynapseAdminRoomListResultRoom` | `GatewayRoomListResultRoom` |
| `SynapseAdminRoomDeleteRequest` | `GatewayRoomDeleteRequest` |
| `SynapseAdminRoomDeleteResponse` | `GatewayRoomDeleteResponse` |
| `SynapseAdminRoomDeleteStatusResponse` | `GatewayRoomDeleteStatusResponse` |
| `SynapseAdminRoomDeleteStatusListResponse` | `GatewayRoomDeleteStatusListResponse` |
| `SynapseAdminRoomMemberListResult` | `GatewayRoomMemberListResult` |
| `SynapseAdminRoomStateResult` | `GatewayRoomStateResult` |
| `SynapseAdminRoomBlockStatusResponse` | `GatewayRoomBlockStatusResponse` |
| `SynapseAdminRoomHierarchyResponse` | `GatewayRoomHierarchyResponse` |
| `SynapseAdminRoomHierarchyRoom` | `GatewayRoomHierarchyRoom` |
| `SynapseAdminSpaceChildEvent` | `GatewaySpaceChildEvent` |
| `SynapseAdminRoomMessagesResponse` | `GatewayRoomMessagesResponse` |
| `SynapseAdminEvent` | `GatewayEvent` |
| `SynapseAdminRoomMessageContextResponse` | `GatewayRoomMessageContextResponse` |
| `SynapseAdminEventContextResponse` | `GatewayEventContextResponse` |
| `SynapseAdminTimestampToEventResponse` | `GatewayTimestampToEventResponse` |
| `SynapseAdminFetchEventResponse` | `GatewayFetchEventResponse` |
| `SynapseAdminPurgeHistoryRequest` | `GatewayPurgeHistoryRequest` |
| `SynapseAdminPurgeHistoryResponse` | `GatewayPurgeHistoryResponse` |
| `SynapseAdminPurgeHistoryStatusResponse` | `GatewayPurgeHistoryStatusResponse` |
| `SynapseAdminJoinRoomRequest` | `GatewayJoinRoomRequest` |
| `SynapseAdminJoinRoomResponse` | `GatewayJoinRoomResponse` |
| `SynapseAdminMakeRoomAdminRequest` | `GatewayMakeRoomAdminRequest` |
| `RoomStatisticsResponse` | `GatewayRoomStatisticsResponse` |

- [x] [8.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [8.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [8.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (2×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (2×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (2×); `SynapseAdminJoinRoomRequest` → `GatewayJoinRoomRequest` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (2×); `SynapseAdminMakeRoomAdminRequest` → `GatewayMakeRoomAdminRequest` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (2×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (2×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (2×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (2×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (2×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (2×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (2×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (4×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (2×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (2×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (2×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (2×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (2×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminJoinRoomRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayJoinRoomRequest.cs` (`git mv`): `SynapseAdminJoinRoomRequest` → `GatewayJoinRoomRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminMakeRoomAdminRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayMakeRoomAdminRequest.cs` (`git mv`): `SynapseAdminMakeRoomAdminRequest` → `GatewayMakeRoomAdminRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminPurgeHistoryRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayPurgeHistoryRequest.cs` (`git mv`): `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminRoomDeleteRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayRoomDeleteRequest.cs` (`git mv`): `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventContextResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayEventContextResponse.cs` (`git mv`): `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminFetchEventResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayFetchEventResponse.cs` (`git mv`): `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminJoinRoomResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayJoinRoomResponse.cs` (`git mv`): `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeHistoryResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayPurgeHistoryResponse.cs` (`git mv`): `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeHistoryStatusResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayPurgeHistoryStatusResponse.cs` (`git mv`): `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomBlockStatusResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomBlockStatusResponse.cs` (`git mv`): `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomDeleteResponse.cs` (`git mv`): `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteStatusListResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomDeleteStatusListResponse.cs` (`git mv`): `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomDeleteStatusResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomDeleteStatusResponse.cs` (`git mv`): `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomHierarchyResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomHierarchyResponse.cs` (`git mv`): `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomHierarchyRoom` → `GatewayRoomHierarchyRoom` (3×); `SynapseAdminSpaceChildEvent` → `GatewaySpaceChildEvent` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomListResult.cs` (`git mv`): `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMemberListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomMemberListResult.cs` (`git mv`): `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMessageContextResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomMessageContextResponse.cs` (`git mv`): `SynapseAdminEvent` → `GatewayEvent` (3×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMessagesResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomMessagesResponse.cs` (`git mv`): `SynapseAdminEvent` → `GatewayEvent` (3×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomStateResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomStateResult.cs` (`git mv`): `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/RoomStatisticsResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomStatisticsResponse.cs` (`git mv`): `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminTimestampToEventResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayTimestampToEventResponse.cs` (`git mv`): `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)
- `src/SynapseAdmin/Components/Pages/RoomDetails.razor.cs`: `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/EventContextMappingExtensions.cs`: `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/RoomMappingExtensions.cs`: `SynapseAdminEvent` → `GatewayEvent` (3×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyRoom` → `GatewayRoomHierarchyRoom` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (3×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (3×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminSpaceChildEvent` → `GatewaySpaceChildEvent` (1×)
- `src/SynapseAdmin/Interfaces/IRoomService.cs`: `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×)
- `src/SynapseAdmin/Services/RoomService.cs`: `SynapseAdminEvent` → `GatewayEvent` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (3×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (2×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (3×); `SynapseAdminSpaceChildEvent` → `GatewaySpaceChildEvent` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdminRoomListResult (2×)`, `SynapseAdminRoomListResultRoom`, `SynapseAdminRoomDeleteRequest (2×)`, `SynapseAdminRoomDeleteResponse (2×)`, `SynapseAdminRoomDeleteStatusResponse`, `SynapseAdminRoomDeleteStatusListResponse`, `SynapseAdminRoomMemberListResult (2×)`, `SynapseAdminRoomStateResult (2×)`, `SynapseAdminRoomBlockStatusResponse`, `SynapseAdminRoomHierarchyResponse`, `SynapseAdminRoomHierarchyRoom`, `SynapseAdminSpaceChildEvent`, `SynapseAdminRoomMessagesResponse`, `SynapseAdminEvent`, `SynapseAdminRoomMessageContextResponse`, `SynapseAdminEventContextResponse`, `SynapseAdminTimestampToEventResponse`, `SynapseAdminFetchEventResponse`, `SynapseAdminPurgeHistoryRequest`, `SynapseAdminPurgeHistoryResponse`, `SynapseAdminPurgeHistoryStatusResponse`, `SynapseAdminJoinRoomRequest`, `SynapseAdminJoinRoomResponse`, `SynapseAdminMakeRoomAdminRequest`, `RoomStatisticsResponse`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (8×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×)
- `tests/SynapseAdmin.Tests/Components/RoomDetailsRoomDeletionTests.cs`: `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (3×)
- `tests/SynapseAdmin.Tests/Components/RoomDetailsStaleSelectionTests.cs`: `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (16×)
- `tests/SynapseAdmin.Tests/Components/RoomGalleryNullMediaTests.cs`: `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceCharacterizationTests.cs`: `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (2×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (3×)
- `tests/SynapseAdmin.Tests/EventForensicsServiceTests.cs`: `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdminEvent` → `GatewayEvent` (2×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (2×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (2×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (2×); `SynapseAdminRoomHierarchyRoom` → `GatewayRoomHierarchyRoom` (2×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (2×); `SynapseAdminSpaceChildEvent` → `GatewaySpaceChildEvent` (1×)
- `tests/SynapseAdmin.Tests/RoomDetailsMappingTests.cs`: `SynapseAdminEvent` → `GatewayEvent` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (2×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (4×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×)
- `tests/SynapseAdmin.Tests/RoomMediaDeduplicationTests.cs`: `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCacheKeyTests.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (2×); `SynapseAdminEvent` → `GatewayEvent` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (4×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (2×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (5×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (3×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (2×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (2×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (5×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (1×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (2×); `SynapseAdminSpaceChildEvent` → `GatewaySpaceChildEvent` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (3×)
- `tests/SynapseAdmin.Tests/TimeZoneAndPurgeTimestampTests.cs`: `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (2×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `RoomStatisticsResponse` → `GatewayRoomStatisticsResponse` (1×); `SynapseAdminEventContextResponse` → `GatewayEventContextResponse` (1×); `SynapseAdminFetchEventResponse` → `GatewayFetchEventResponse` (1×); `SynapseAdminJoinRoomResponse` → `GatewayJoinRoomResponse` (1×); `SynapseAdminPurgeHistoryRequest` → `GatewayPurgeHistoryRequest` (1×); `SynapseAdminPurgeHistoryResponse` → `GatewayPurgeHistoryResponse` (1×); `SynapseAdminPurgeHistoryStatusResponse` → `GatewayPurgeHistoryStatusResponse` (1×); `SynapseAdminRoomBlockStatusResponse` → `GatewayRoomBlockStatusResponse` (1×); `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest` (1×); `SynapseAdminRoomDeleteResponse` → `GatewayRoomDeleteResponse` (1×); `SynapseAdminRoomDeleteStatusListResponse` → `GatewayRoomDeleteStatusListResponse` (1×); `SynapseAdminRoomDeleteStatusResponse` → `GatewayRoomDeleteStatusResponse` (1×); `SynapseAdminRoomHierarchyResponse` → `GatewayRoomHierarchyResponse` (1×); `SynapseAdminRoomListResult` → `GatewayRoomListResult` (2×); `SynapseAdminRoomListResultRoom` → `GatewayRoomListResultRoom` (1×); `SynapseAdminRoomMemberListResult` → `GatewayRoomMemberListResult` (1×); `SynapseAdminRoomMessageContextResponse` → `GatewayRoomMessageContextResponse` (1×); `SynapseAdminRoomMessagesResponse` → `GatewayRoomMessagesResponse` (1×); `SynapseAdminRoomStateResult` → `GatewayRoomStateResult` (1×); `SynapseAdminTimestampToEventResponse` → `GatewayTimestampToEventResponse` (1×)

</details>

### Phase 9: DTO names: media (`dto-media`)

Branch `ai/feature/gateway-naming-dto-media`. Dry run: 37 files, 179 insertions, 190 deletions.

| Old name | New name |
|---|---|
| `SynapseAdminUserMediaResult` | `GatewayUserMediaResult` |
| `SynapseAdminRoomMediaListResult` | `GatewayRoomMediaListResult` |
| `SynapseAdminDeleteMediaResponse` | `GatewayDeleteMediaResponse` |
| `SynapseAdminMediaMetadataResponse` | `GatewayMediaMetadataResponse` |
| `SynapseAdminPurgeMediaCacheResponse` | `GatewayPurgeMediaCacheResponse` |
| `UserMediaStatisticsResponse` | `GatewayUserMediaStatisticsResponse` |
| `MediaDownload` | `GatewayMediaDownload` |
| `MediaDownloadStatus` | `GatewayMediaDownloadStatus` |
| `MediaByteRange` | `GatewayMediaByteRange` |

- [x] [9.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [9.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [9.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs`: `MediaByteRange` → `GatewayMediaByteRange` (2×); `MediaDownload` → `GatewayMediaDownload` (5×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (3×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (4×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (3×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (2×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (2×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (2×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/MediaByteRange.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminDeleteMediaResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayDeleteMediaResponse.cs` (`git mv`): `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MediaDownload.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayMediaDownload.cs` (`git mv`): `MediaDownload` → `GatewayMediaDownload` (2×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (4×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminMediaMetadataResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayMediaMetadataResponse.cs` (`git mv`): `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminPurgeMediaCacheResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayPurgeMediaCacheResponse.cs` (`git mv`): `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRoomMediaListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomMediaListResult.cs` (`git mv`): `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminUserMediaResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserMediaResult.cs` (`git mv`): `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/UserMediaStatisticsResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayUserMediaStatisticsResponse.cs` (`git mv`): `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `src/SynapseAdmin/Controllers/MediaController.cs`: `MediaByteRange` → `GatewayMediaByteRange` (2×); `MediaDownload` → `GatewayMediaDownload` (2×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (2×)
- `src/SynapseAdmin/Controllers/PartialMediaResult.cs`: `MediaDownload` → `GatewayMediaDownload` (1×)
- `src/SynapseAdmin/Extensions/Mapping/RoomMappingExtensions.cs`: `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/UserMappingExtensions.cs`: `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `src/SynapseAdmin/Interfaces/IMediaService.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (2×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (1×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×)
- `src/SynapseAdmin/Services/MediaService.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (3×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (3×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (4×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (3×)
- `src/SynapseAdmin/Services/UserService.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdminUserMediaResult (2×)`, `SynapseAdminRoomMediaListResult (2×)`, `SynapseAdminDeleteMediaResponse`, `SynapseAdminMediaMetadataResponse`, `SynapseAdminPurgeMediaCacheResponse`, `UserMediaStatisticsResponse`, `MediaDownload`, `MediaDownloadStatus`, `MediaByteRange`
- `tests/SynapseAdmin.Gateways.Tests/JsonStringConverterTests.cs`: `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayUrlTests.cs`: `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×)
- `tests/SynapseAdmin.Tests/Components/MediaMaintenanceTests.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (3×)
- `tests/SynapseAdmin.Tests/Components/RoomGalleryNullMediaTests.cs`: `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×)
- `tests/SynapseAdmin.Tests/Components/ToolPageSnackbarTests.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (2×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (3×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (3×)
- `tests/SynapseAdmin.Tests/MediaControllerConditionalTests.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (7×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (5×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×)
- `tests/SynapseAdmin.Tests/MediaServiceCharacterizationTests.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (1×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (2×)
- `tests/SynapseAdmin.Tests/RoomMediaDeduplicationTests.cs`: `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (3×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (4×)
- `tests/SynapseAdmin.Tests/RoomMediaMetadataCopyTests.cs`: `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (3×)
- `tests/SynapseAdmin.Tests/RoomServiceCharacterizationTests.cs`: `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×)
- `tests/SynapseAdmin.Tests/SecurityInfrastructureTests.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (3×); `MediaDownloadStatus` → `GatewayMediaDownloadStatus` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (1×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (1×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `MediaByteRange` → `GatewayMediaByteRange` (1×); `MediaDownload` → `GatewayMediaDownload` (1×); `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (2×); `SynapseAdminMediaMetadataResponse` → `GatewayMediaMetadataResponse` (2×); `SynapseAdminPurgeMediaCacheResponse` → `GatewayPurgeMediaCacheResponse` (1×); `SynapseAdminRoomMediaListResult` → `GatewayRoomMediaListResult` (1×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (2×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (1×)
- `tests/SynapseAdmin.Tests/UserMediaDeletionTests.cs`: `SynapseAdminDeleteMediaResponse` → `GatewayDeleteMediaResponse` (3×); `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (1×)
- `tests/SynapseAdmin.Tests/UserMediaPaginationTests.cs`: `SynapseAdminUserMediaResult` → `GatewayUserMediaResult` (4×); `UserMediaStatisticsResponse` → `GatewayUserMediaStatisticsResponse` (5×)

</details>

### Phase 10: DTO names: server administration (`dto-server`)

Branch `ai/feature/gateway-naming-dto-server`. Dry run: 36 files, 168 insertions, 188 deletions.

| Old name | New name |
|---|---|
| `SynapseAdminRegistrationTokenListResult` | `GatewayRegistrationTokenListResult` |
| `SynapseAdminRegistrationTokenListResultToken` | `GatewayRegistrationTokenListResultToken` |
| `SynapseAdminRegistrationTokenCreateRequest` | `GatewayRegistrationTokenCreateRequest` |
| `SynapseAdminRegistrationTokenUpdateRequest` | `GatewayRegistrationTokenUpdateRequest` |
| `SynapseAdminEventReportListResult` | `GatewayEventReportListResult` |
| `SynapseAdminEventReportListResultReport` | `GatewayEventReportListResultReport` |
| `SynapseAdminEventReportDetailsResponse` | `GatewayEventReportDetailsResponse` |
| `EventReportListFilter` | `GatewayEventReportListFilter` |
| `SynapseAdminDestinationListResult` | `GatewayDestinationListResult` |
| `SynapseAdminDestinationListResultDestination` | `GatewayDestinationListResultDestination` |
| `SendServerNoticeRequest` | `GatewaySendServerNoticeRequest` |
| `SendServerNoticeResponse` | `GatewaySendServerNoticeResponse` |
| `SynapseAdminBackgroundUpdatesEnabledResponse` | `GatewayBackgroundUpdatesEnabledResponse` |
| `SynapseAdminBackgroundUpdatesStatusResponse` | `GatewayBackgroundUpdatesStatusResponse` |
| `SynapseVersionResponse` | `GatewayVersionResponse` |

- [x] [10.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [10.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [10.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixAuthGateway.cs`: `SynapseVersionResponse` → `GatewayVersionResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeRequest` → `GatewaySendServerNoticeRequest` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (2×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (2×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (2×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (2×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (2×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (2×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (4×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (3×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/EventReportListFilter.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayEventReportListFilter.cs` (`git mv`): `EventReportListFilter` → `GatewayEventReportListFilter` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/SynapseAdminRegistrationTokenRequests.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayRegistrationTokenRequests.cs` (`git mv`): `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (2×)
- `src/SynapseAdmin.Gateways/Models/Requests/SendServerNoticeRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewaySendServerNoticeRequest.cs` (`git mv`): `SendServerNoticeRequest` → `GatewaySendServerNoticeRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/GatewayUserUpsertRequest.cs`: `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminBackgroundUpdatesEnabledResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayBackgroundUpdatesEnabledResponse.cs` (`git mv`): `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminBackgroundUpdatesStatusResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayBackgroundUpdatesStatusResponse.cs` (`git mv`): `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminDestinationListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayDestinationListResult.cs` (`git mv`): `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminDestinationListResultDestination` → `GatewayDestinationListResultDestination` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventReportDetailsResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayEventReportDetailsResponse.cs` (`git mv`): `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminEventReportListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayEventReportListResult.cs` (`git mv`): `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminEventReportListResultReport` → `GatewayEventReportListResultReport` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseAdminRegistrationTokenListResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayRegistrationTokenListResult.cs` (`git mv`): `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (1×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×)
- `src/SynapseAdmin.Gateways/Models/Responses/SendServerNoticeResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewaySendServerNoticeResponse.cs` (`git mv`): `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/SynapseVersionResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayVersionResponse.cs` (`git mv`): `SynapseVersionResponse` → `GatewayVersionResponse` (1×)
- `src/SynapseAdmin/Components/Pages/EventReports.razor.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×)
- `src/SynapseAdmin/Extensions/Mapping/BackgroundUpdatesMappingExtensions.cs`: `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/EventReportMappingExtensions.cs`: `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (2×); `SynapseAdminEventReportListResultReport` → `GatewayEventReportListResultReport` (2×)
- `src/SynapseAdmin/Extensions/Mapping/FederationMappingExtensions.cs`: `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (2×); `SynapseAdminDestinationListResultDestination` → `GatewayDestinationListResultDestination` (2×)
- `src/SynapseAdmin/Extensions/Mapping/RegistrationTokenMappingExtensions.cs`: `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×)
- `src/SynapseAdmin/Interfaces/IEventReportService.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×)
- `src/SynapseAdmin/Services/EventReportService.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (4×)
- `src/SynapseAdmin/Services/RegistrationTokenService.cs`: `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `SynapseAdminRegistrationTokenListResult (2×)`, `SynapseAdminRegistrationTokenListResultToken`, `SynapseAdminRegistrationTokenCreateRequest (2×)`, `SynapseAdminRegistrationTokenUpdateRequest (2×)`, `SynapseAdminEventReportListResult (2×)`, `SynapseAdminEventReportListResultReport`, `SynapseAdminEventReportDetailsResponse`, `EventReportListFilter`, `SynapseAdminDestinationListResult (2×)`, `SynapseAdminDestinationListResultDestination`, `SendServerNoticeRequest`, `SendServerNoticeResponse`, `SynapseAdminBackgroundUpdatesEnabledResponse`, `SynapseAdminBackgroundUpdatesStatusResponse`, `SynapseVersionResponse`
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (1×)
- `tests/SynapseAdmin.Gateways.Tests/SynapseAdminGatewayCharacterizationTests.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (2×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (4×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (5×)
- `tests/SynapseAdmin.Tests/BackgroundUpdatesServiceCharacterizationTests.cs`: `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (2×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (2×)
- `tests/SynapseAdmin.Tests/Components/EventReportsFilterTests.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (6×)
- `tests/SynapseAdmin.Tests/EventReportServiceCharacterizationTests.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (12×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (4×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (2×)
- `tests/SynapseAdmin.Tests/FederationServiceCharacterizationTests.cs`: `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (7×); `SynapseAdminDestinationListResultDestination` → `GatewayDestinationListResultDestination` (1×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (4×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminDestinationListResultDestination` → `GatewayDestinationListResultDestination` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (2×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminEventReportListResultReport` → `GatewayEventReportListResultReport` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (1×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (1×)
- `tests/SynapseAdmin.Tests/RegistrationTokenServiceCharacterizationTests.cs`: `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (2×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (1×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (1×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `EventReportListFilter` → `GatewayEventReportListFilter` (1×); `SendServerNoticeResponse` → `GatewaySendServerNoticeResponse` (1×); `SynapseAdminBackgroundUpdatesEnabledResponse` → `GatewayBackgroundUpdatesEnabledResponse` (1×); `SynapseAdminBackgroundUpdatesStatusResponse` → `GatewayBackgroundUpdatesStatusResponse` (1×); `SynapseAdminDestinationListResult` → `GatewayDestinationListResult` (1×); `SynapseAdminEventReportDetailsResponse` → `GatewayEventReportDetailsResponse` (1×); `SynapseAdminEventReportListResult` → `GatewayEventReportListResult` (1×); `SynapseAdminRegistrationTokenCreateRequest` → `GatewayRegistrationTokenCreateRequest` (1×); `SynapseAdminRegistrationTokenListResult` → `GatewayRegistrationTokenListResult` (2×); `SynapseAdminRegistrationTokenListResultToken` → `GatewayRegistrationTokenListResultToken` (2×); `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest` (1×); `SynapseVersionResponse` → `GatewayVersionResponse` (1×)

</details>

### Phase 11: DTO names: login, discovery and Client-Server (`dto-client`)

Branch `ai/feature/gateway-naming-dto-client`. Dry run: 26 files, 48 insertions, 55 deletions.

| Old name | New name |
|---|---|
| `LoginResponse` | `GatewayLoginResponse` |
| `HomeserverEndpoints` | `GatewayHomeserverEndpoints` |
| `MatrixEventResponse` | `GatewayMatrixEventResponse` |
| `MatrixPublicRoomDirectoryResult` | `GatewayMatrixPublicRoomDirectoryResult` |
| `MatrixRoomInviteRequest` | `GatewayMatrixRoomInviteRequest` |

- [x] [11.1] Branch from `feature/gateway-naming`, apply the changes below, nothing else
- [x] [11.2] `dotnet build` (0 errors, no new warning) and `dotnet test` (all pass, `GatewayNamingTests` included)
- [x] [11.3] One commit, push, PR into `feature/gateway-naming`, review

<details><summary>Files and changes</summary>

- `src/SynapseAdmin.Gateways/Infrastructure/GenericMatrixGateway.cs`: `LoginResponse` → `GatewayLoginResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/HomeserverDiscoveryClient.cs`: `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (2×); `LoginResponse` → `GatewayLoginResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixAuthGateway.cs`: `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (2×); `LoginResponse` → `GatewayLoginResponse` (1×)
- `src/SynapseAdmin.Gateways/Infrastructure/MatrixGatewayBase.cs`: `LoginResponse` → `GatewayLoginResponse` (1×); `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (3×)
- `src/SynapseAdmin.Gateways/Infrastructure/SynapseAdminGateway.cs`: `LoginResponse` → `GatewayLoginResponse` (2×)
- `src/SynapseAdmin.Gateways/Infrastructure/TuwunelAdminGateway.cs`: `MatrixRoomInviteRequest` → `GatewayMatrixRoomInviteRequest` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IHomeserverDiscoveryClient.cs`: `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (1×); `LoginResponse` → `GatewayLoginResponse` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixAuthGateway.cs`: `LoginResponse` → `GatewayLoginResponse` (1×)
- `src/SynapseAdmin.Gateways/Interfaces/IMatrixGateway.cs`: `LoginResponse` → `GatewayLoginResponse` (1×); `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Requests/MatrixRoomInviteRequest.cs` → `src/SynapseAdmin.Gateways/Models/Requests/GatewayMatrixRoomInviteRequest.cs` (`git mv`): `MatrixRoomInviteRequest` → `GatewayMatrixRoomInviteRequest` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/HomeserverEndpoints.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayHomeserverEndpoints.cs` (`git mv`): `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/LoginResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayLoginResponse.cs` (`git mv`): `LoginResponse` → `GatewayLoginResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MatrixEventResponse.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayMatrixEventResponse.cs` (`git mv`): `MatrixEventResponse` → `GatewayMatrixEventResponse` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/MatrixPublicRoomDirectoryResult.cs` → `src/SynapseAdmin.Gateways/Models/Responses/GatewayMatrixPublicRoomDirectoryResult.cs` (`git mv`): `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (1×)
- `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomListResult.cs`: `MatrixEventResponse` → `GatewayMatrixEventResponse` (3×)
- `src/SynapseAdmin.Gateways/Models/Responses/GatewayRoomStateResult.cs`: `MatrixEventResponse` → `GatewayMatrixEventResponse` (1×)
- `src/SynapseAdmin/Extensions/Mapping/RoomMappingExtensions.cs`: `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (1×)
- `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: pending entries removed: `LoginResponse (2×)`, `HomeserverEndpoints`, `MatrixEventResponse (2×)`, `MatrixPublicRoomDirectoryResult`, `MatrixRoomInviteRequest`
- `tests/SynapseAdmin.Gateways.Tests/HomeserverDiscoveryClientTests.cs`: `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayCacheTests.cs`: `LoginResponse` → `GatewayLoginResponse` (1×); `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (1×)
- `tests/SynapseAdmin.Gateways.Tests/MatrixAuthGatewayProbeTests.cs`: `HomeserverEndpoints` → `GatewayHomeserverEndpoints` (2×); `LoginResponse` → `GatewayLoginResponse` (1×)
- `tests/SynapseAdmin.Tests/MappingExtensionsTests.cs`: `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (4×)
- `tests/SynapseAdmin.Tests/RoomDetailsMappingTests.cs`: `MatrixEventResponse` → `GatewayMatrixEventResponse` (1×)
- `tests/SynapseAdmin.Tests/SecurityInfrastructureTests.cs`: `LoginResponse` → `GatewayLoginResponse` (3×)
- `tests/SynapseAdmin.Tests/UserExperimentalFeaturesTests.cs`: `LoginResponse` → `GatewayLoginResponse` (1×); `MatrixPublicRoomDirectoryResult` → `GatewayMatrixPublicRoomDirectoryResult` (1×)
- `tests/SynapseAdmin.Tests/UserServiceCharacterizationTests.cs`: `LoginResponse` → `GatewayLoginResponse` (2×)

</details>

### Phase 12: Final guard state (`guards-final`)

Branch `ai/feature/gateway-naming-guards-final`. Dry run: 2 files, +14 −31.

- [x] [12.1] `tests/SynapseAdmin.Gateways.Tests/GatewayNamingTests.cs`: the three pending lists (empty by now) removed; each test asserts `Assert.Empty(…)` (the `.Order(…)` calls go with the lists); the class summary loses the paragraph about pending lists and names ADR 0008
- [x] [12.2] `tests/SynapseAdmin.Tests/AppBoundaryTests.cs`: the `GatewayNamespaces` list (four namespaces) removed; `App_DefinesNoTypeInTheGatewayNamespaces` checks every namespace that is `SynapseAdmin.Gateways` or starts with `SynapseAdmin.Gateways.`; its summary says so
- [x] [12.3] `dotnet build`, `dotnet test` (full suite), one commit, push, PR, review

### Phase 13: Documentation (`docs`)

Branch `ai/feature/gateway-naming-docs`. Markdown only, so no build or test run (AGENTS.md "Pre-push verification").

- [x] [13.1] AGENTS.md
  - Project Structure, `src/SynapseAdmin.Gateways/` lines: "same folders and namespaces as in the app" → the app's folder layout under the namespace `SynapseAdmin.Gateways`; `Infrastructure/` lists the gateways, factory, discovery client and `AddMatrixGateways` directly (no `Gateways/` subfolder), plus `Helpers/RoomSortKeys`, `Serialization/JsonStringConverter`; `Interfaces/` lists `IMatrixGateway`, `IMatrixAuthGateway`, `IHomeserverDiscoveryClient`, `IHomeserverDestinationPolicy`; `Models/`: `MediaDownload` → `GatewayMediaDownload`
  - N-Tier Separation: `Infrastructure/Gateways/` → `Infrastructure/`
  - Gateway Pattern & Capability Checks: "keeps the app's folders and namespaces: a new gateway class goes in its `Infrastructure/Gateways/`, a new gateway interface member in its `Interfaces/Gateways/` …" → uses the app's folder layout under `SynapseAdmin.Gateways` (ADR 0008): a new gateway class in its `Infrastructure/`, an interface member in its `Interfaces/`, a wire DTO in `Models/Requests/` or `Models/Responses/` named `Gateway` + the rest of the name (`GatewayRoomListResult`); no gateway type in a namespace of the app's; `GatewayNamingTests` joins the boundary tests named there
  - Synapse Admin API as the Contract: "nothing outside `Infrastructure/Gateways/` compares `ServerBrand`" → "nothing outside the gateway's `Infrastructure/`"
  - Boundaries, Always: "Dispose `MediaDownload`" → `GatewayMediaDownload`
  - Known Pitfalls: the entry "Gateway DTO Names Shared with `LibMatrix`" removed
  - Known Pitfalls, `MatrixHttpClient` Omits Null Properties: `SynapseAdminRegistrationTokenUpdateRequest` → `GatewayRegistrationTokenUpdateRequest`, `SynapseAdminRoomDeleteRequest` → `GatewayRoomDeleteRequest`
  - Known Pitfalls, Room Recovery: `SynapseAdminMakeRoomAdminRequest` → `GatewayMakeRoomAdminRequest`
- [x] [13.2] ARCHITECTURE.md
  - §3 table, Gateway & Discovery Layer: `Infrastructure/Gateways/`, `Interfaces/Gateways/` → `Infrastructure/`, `Interfaces/`, namespace `SynapseAdmin.Gateways`
  - §3 Layering rules, Gateway library: the sentence "Folders and namespaces are the same as when the files lived in the app, so a namespace such as `SynapseAdmin.Models` spans both assemblies …" → the gateway's namespaces are its own (the app's layout under `SynapseAdmin.Gateways`, ADR 0008), no namespace spans both assemblies, DTOs are named `Gateway…`; `GatewayNamingTests` added to the boundary tests listed there
  - §5 login flow: `HomeserverEndpoints` → `GatewayHomeserverEndpoints`; §5 media flow: `MediaDownload` → `GatewayMediaDownload`
  - §9: new row ADR 0008 "Gateway namespaces and DTO names of their own" (layout C, prefix `Gateway…`, mechanical renames only, the rejected alternatives of PLAN.md §3), Accepted, date of the final merge; ADR 0007's "Renaming the namespaces to `SynapseAdmin.Gateways.*` is deferred (#643)" → "… was done by ADR 0008"
- [x] [13.3] CODEREVIEWTEMPLATE.md: `MediaDownload` → `GatewayMediaDownload` (severity table, Medium)
- [x] [13.4] Search again for every old name and namespace in the Markdown files outside `docs/archive/` and `reviews/` (those keep their history); one commit, push, PR, review

### Phase 14: No prefix (`no-prefix`)

Added after phase 13 (owner, 2026-12-08): a prefix that repeats the namespace isn't .NET's naming convention, so the DTOs lose `Gateway` again, and the nested types get the short names proposed before "mechanical only" was decided. Branch `ai/feature/gateway-naming-no-prefix`, four commits.

- [x] [14.1] Nested DTOs shortened (`RoomListResult.Room`, `.User`, `.Report`, `.Device`, `RegistrationTokenListResult.RegistrationToken`, `DestinationListResult.FederationDestination`), the two SDK lookalikes renamed (`GatewayLoginResponse` → `GatewayAccessTokenResponse`, `GatewayMatrixEventResponse` → `GatewayStateEventResponse`)
- [x] [14.2] `Gateway` dropped from the 66 top-level DTOs, 59 files `git mv`; `GatewayNamingTests.EveryDto_IsNamedWithoutAPrefix` replaces the prefix check; new `AppBoundaryTests.App_SharesNoTypeNameWithTheGateway`
- [x] [14.3] AGENTS.md, ARCHITECTURE.md (ADR 0008 rewritten: no prefix, `Gateway…` rejected), CODEREVIEWTEMPLATE.md
- [x] [14.4] `Event` (the messages API's event, formerly `SynapseAdminEvent`) → `RoomEvent`, too generic without a prefix (owner)

### Phase 15: `Response` for every response body (`response-suffix`)

Added after phase 14 (owner, 2026-12-08): `…Result` and `…Response` marked no difference (every `…Result` was a list taken from `LibMatrix`'s names, but several lists were `…Response`), and a result in the app is an operation's outcome (`OperationResult`). Branch `ai/feature/gateway-naming-response-suffix`, two commits.

- [x] [15.1] The 11 `…Result` DTOs renamed to `…Response` (`RoomListResult` → `RoomListResponse`, `UserMediaResult` → `UserMediaResponse`, `MatrixPublicRoomDirectoryResult` → `MatrixPublicRoomDirectoryResponse`, …), 11 files `git mv`; new `GatewayNamingTests.NoDto_IsNamedResult`
- [x] [15.2] AGENTS.md (DTO naming rule), ARCHITECTURE.md (ADR 0008)

### Phase 16: CI trigger after all (`ci`)

Phase 1 was skipped; the owner wants CI on the integration branch before the final review after all (2026-12-08). Branch `ai/feature/gateway-naming-ci`, one commit.

- [x] [16.1] `feature/gateway-naming` added to the `pull_request` branches of `.github/workflows/dotnet.yml` and `docker-image.yml` (CodeQL stays on `main`, as AGENTS.md's Integration Branches rule says); pull requests build the Docker image but don't push or sign it

### Phase F: Finish (`final`)

- [ ] [F.1] Branch `ai/feature/gateway-naming-final`: the CI triggers of phase 16 removed again, PLAN.md and TODO.md reset to their templates from `main`, ADR 0008 dated with the final merge; one commit, PR, review
- [ ] [F.2] Smoke test of `feature/gateway-naming` against a homeserver (login, user list, room details, media preview)
- [ ] [F.3] PR `feature/gateway-naming` → `main` (`Resolves #643`), merged with a merge commit, no squash; delete the integration branch and the phase branches

## ⛔ Blocked

- [ ] 

## 📋 Backlog

- [ ] 

## 🐛 Bugs / Follow-ups Found During Work

- [ ] 

## ✅ Done

- [x] 2026-12-07 – [0] Plan and dry run (PLAN.md §10), merged (#659)
- [x] 2026-12-07 – [1] Skipped: no CI trigger for the integration branch (owner)
- [x] 2026-12-07 – [2] `GatewayNamingTests` added; build 0 errors, tests 564 + 1,985 pass; merged (#660)
- [x] 2026-12-07 – [3] DTO namespaces moved by script; 128 files, identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#661)
- [x] 2026-12-07 – [4] Gateway and interface folders up one level, namespaces moved by script; 77 files (12 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#662)
- [x] 2026-12-07 – [5] Formerly shared namespaces and root namespace moved by script; 56 files, identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#663)
- [x] 2026-12-07 – [6] Test namespaces moved by script; 34 files, identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#664)
- [x] 2026-12-07 – [7] User DTOs renamed by script; 35 files (15 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#665)
- [x] 2026-12-07 – [8] Room DTOs renamed by script; 46 files (21 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#666)
- [x] 2026-12-07 – [9] Media DTOs renamed by script; 37 files (7 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#667)
- [x] 2026-12-07 – [10] Server administration DTOs renamed by script; 36 files (11 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#668)
- [x] 2026-12-07 – [11] Login, discovery and Client-Server DTOs renamed by script; 26 files (5 renames), identical to the list; build 0 errors, tests 564 + 1,985 pass; merged (#669)
- [x] 2026-12-07 – [12] Pending lists removed, `AppBoundaryTests` checks all of `SynapseAdmin.Gateways`; 2 files, +14 −34 (the dry run's +14 −31 left three blank lines where the lists were); build 0 errors, tests 564 + 1,985 pass; merged (#670)
- [x] 2026-12-07 – [13.1–13.4] AGENTS.md, ARCHITECTURE.md (new ADR 0008), CODEREVIEWTEMPLATE.md; no old name or namespace left in the Markdown files outside `docs/archive/`, `reviews/`, PLAN.md, TODO.md and ADR 0008's examples; merged (#671)
- [x] 2026-12-08 – [14.1–14.4] Prefix dropped, `Event` → `RoomEvent`, nested DTOs shortened, two lookalikes renamed; build 0 errors, tests 564 + 1,986 pass; both new guard checks fail on probe types
- [x] 2026-12-08 – [14.5] Phase 14 reviewed and merged (#672)
- [x] 2026-12-08 – [15.1–15.2] `…Result` → `…Response` for 11 DTOs; build 0 errors, tests 565 + 1,986 pass; the new guard fails on probe types
- [x] 2026-12-08 – [15.3] Phase 15 reviewed and merged (#673)
- [x] 2026-12-08 – [16.1] CI trigger for the integration branch

## Definition of Done (applies to every task)

- [ ] Code implemented according to [PLAN.md](./PLAN.md) and [AGENTS.md](./AGENTS.md) conventions
- [ ] Unit, bUnit, and/or integration tests added/updated and passing (`dotnet test`)
- [ ] Solution builds cleanly with no warnings/errors introduced (`dotnet build`)
- [ ] [SPEC.md](./SPEC.md) `[Planned]` tags finalized (and [ARCHITECTURE.md](./ARCHITECTURE.md) / localization updated if applicable)
- [ ] No secrets, tokens, or real user PII committed
