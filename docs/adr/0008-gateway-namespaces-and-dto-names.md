# ADR 0008: Gateway namespaces and DTO names of its own

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

After [ADR 0007](./0007-gateway-class-library.md), the gateway library kept the app's namespaces, so namespaces spanned both assemblies. Its wire DTOs carried prefixes (`SynapseAdmin…`, `Synapse…`) and, for 11 list reads, the `…Result` suffix taken from `LibMatrix`'s names. 15 DTO names clashed with `LibMatrix` types (#643).

## Decision

- **Namespaces:** every gateway type lives under `SynapseAdmin.Gateways`, in the app's folder layout without the former `…/Gateways` subfolders (`SynapseAdmin.Gateways.Infrastructure`, `.Interfaces`, `.Models`, `.Models.Requests`, `.Models.Responses`, `.Extensions`), so no namespace spans the app and the gateway. The gateway tests use `SynapseAdmin.Gateways.Tests`, the shared test support `SynapseAdmin.TestSupport`. The gateway's `Models/` holds the DTOs and its exceptions, the app's `Models/` its `OperationResult` and `ViewModels/`.
- **No prefix:** every wire DTO is named for what it holds, since its namespace already says it is the gateway's: a leading `SynapseAdmin` or `Synapse` goes (`SynapseAdminRoomMemberListResult` → `RoomMemberListResponse`, `SynapseVersionResponse` → `VersionResponse`).
- **`Response`, not `Result`:** every response body ends in `Response`. The 11 list DTOs that had taken `…Result` from `LibMatrix`'s names (`SynapseAdminRoomListResult` → `RoomListResponse`, `SynapseAdminUserMediaResult` → `UserMediaResponse`) follow the rest, because a result in the app is an operation's outcome (`OperationResult`), and the two suffixes didn't mark any difference.
- **Nested DTOs** don't repeat their outer type's name (`RoomListResponse.Room`, `UserListResponse.User`; `RegistrationTokenListResponse.RegistrationToken` and `DestinationListResponse.FederationDestination`, because `Token` and `Destination` are property names there).
- **Names `LibMatrix` also uses** get names of their own: `LoginResponse` → `AccessTokenResponse` (password login and the shadow login both answer with an access token) and `MatrixEventResponse` → `StateEventResponse` (only room state uses it). `SynapseAdminEvent`, which would have become the generic `Event`, is `RoomEvent`. This ends the 15 name clashes with `LibMatrix` types.
- Log categories of gateway classes carry the new namespaces.

## Alternatives Considered

All rejected:

- **Keeping the folders** (`SynapseAdmin.Gateways.Infrastructure.Gateways`).
- **A library layout with the public API in the root namespace:** every placement rule would change.
- **The prefix `SynapseGateway`:** longer names.
- **The prefix `Synapse`:** wrong for the Client-Server DTOs, and close to `LibMatrix`'s own `Synapse…` types.
- **The prefix `Matrix` for the Client-Server DTOs:** `LibMatrix`'s naming space; the API behind a read is the gateway's choice, not the app's.
- **The prefix `Gateway`:** implemented first and dropped before the merge. A prefix that repeats the namespace isn't .NET's naming convention, and since the app can't compile against `LibMatrix`, clashes matter only inside the gateway, where two remained.
- **A suffix such as `Dto`:** the names already end in `Response` or `Request`.
- **Keeping `…Result` for list reads:** several lists already ended in `…Response`.
- Other corrected names.

## Consequences

Tests keep the rules:

- `GatewayNamingTests`: every gateway type under `SynapseAdmin.Gateways`, no DTO with a `Gateway` or `Synapse` prefix or a `Result` suffix, no nested DTO repeating its outer type's name, no public type with the name of a public SDK type.
- `AppBoundaryTests`: no app type in the gateway namespaces or with a gateway type's name, because in a file of the app's namespace the app's type would win without a warning; and `ServerBrand` named only by the dashboard ([ADR 0006](./0006-synapse-admin-api-as-contract.md)).
