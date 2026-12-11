# ADR 0001: Isolate the Matrix SDK behind a gateway

- **Status:** Accepted
- **Date:** 2026

## Context

The app talks to Matrix through the `LibMatrix` and `ArcaneLibs` SDKs, which are git submodules. Synapse and compatible servers such as Tuwunel have API quirks the SDK doesn't handle (for example a numeric or string `next_token`), and the submodules must not be modified for the app's workarounds.

## Decision

Isolate `LibMatrix` and `ArcaneLibs` behind `IMatrixGateway` and `SynapseCompatibleAdminGateway`, which handles the API quirks (`JsonStringConverter`) without modifying the submodules. The gateway supported Synapse and Tuwunel >= 1.8.1 at the time (today 1.8.2, SPEC.md §10).

`SynapseCompatibleAdminGateway` was renamed `SynapseAdminGateway` by [ADR 0006](./0006-synapse-admin-api-as-contract.md). It superseded the former SDK-based class of that name, removed in #397.

## Consequences

Since [ADR 0007](./0007-gateway-class-library.md), the assembly boundary enforces the isolation: the app and its tests can't compile against `LibMatrix` or `ArcaneLibs` (`PrivateAssets="compile"` on the gateway's references), `AppBoundaryTests` checks that neither references them, and `GatewayAssemblyBoundaryTests` that no public gateway type shows one of their types.
