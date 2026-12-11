# ADR 0007: The gateway layer is its own class library

- **Status:** Accepted
- **Date:** 2026-12-04

## Context

The gateway layer (ADR 0001, ADR 0006) lived inside the web app, so nothing but convention kept the app from compiling against `LibMatrix` or from reaching a concrete gateway.

## Decision

Move the gateway layer into its own class library, `src/SynapseAdmin.Gateways`, in the same repository and solution, with its folders and namespaces unchanged (the moved files are pure renames). The library is a Synapse compatibility gateway (ADR 0006, `TuwunelAdminGateway` and the brand probe included):

- It is a plain `Microsoft.NET.Sdk` class library and needs no ASP.NET Core host. The app registers the gateways with `AddMatrixGateways(policy)` (`GatewayServiceCollectionExtensions`), which a bare `ServiceCollection` can call as well.
- Only it knows `LibMatrix` and `ArcaneLibs`: it references `LibMatrix` with `PrivateAssets="compile"`, so the app and its tests get the DLLs at run time but can't compile against them. Only the gateway tests reference `LibMatrix` themselves.
- It doesn't decide where it may connect: the app's `HomeserverDestinationPolicy` does, through `IHomeserverDestinationPolicy`, whose three members are the checks the gateway makes (entered URL, every requested URL, every resolved address).
- The concrete gateways are `internal`, so the app reaches them only through `IMatrixAuthGateway` and `IMatrixGateway`, and no public gateway type shows a `LibMatrix` or `ArcaneLibs` type.
- Its tests get a project of their own, `tests/SynapseAdmin.Gateways.Tests`.

## Alternatives Considered

- **A separate repository:** rejected; there is no other consumer yet, and every feature changes gateway and app together.
- **An ASP.NET Core framework reference in the library:** rejected.
- **The policy implementation in the library:** rejected; where the app may connect is the app's decision.
- **An app-side `HttpClient` handler instead of the policy hook:** rejected; a security redesign, not a move.
- **Renaming the namespaces to `SynapseAdmin.Gateways.*` in the same step:** deferred; [ADR 0008](./0008-gateway-namespaces-and-dto-names.md) did it.

## Consequences

Boundary tests enforce the decision:

- `GatewayAssemblyBoundaryTests`: no app, MudBlazor or ASP.NET Core reference, no policy implementation, the concrete types not public, the three policy members, internals visible only to the gateway tests, no SDK type in the public API.
- `AppBoundaryTests`: no `LibMatrix` or `ArcaneLibs` reference in the app or its tests.
- `DestinationPolicyHookTests`: discovery and login ask the policy at every step.
