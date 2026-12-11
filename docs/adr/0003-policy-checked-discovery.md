# ADR 0003: Policy-checked homeserver discovery

- **Status:** Accepted
- **Date:** 2026

## Context

`LibMatrix`'s homeserver resolver follows `.well-known` delegation and redirects without validating the destinations, so a login form would let anyone make the server send requests to internal addresses (SSRF).

## Decision

Route all unauthenticated discovery and password login through `HomeserverDiscoveryClient` + `IHomeserverDestinationPolicy` (`HOMESERVER_ALLOWLIST`), with connect-time IP validation (`SocketsHttpHandler.ConnectCallback`), bypassing `LibMatrix`'s unvalidated resolver.

## Consequences

Calls after login are not re-checked at connect time ([ARCHITECTURE.md](../../ARCHITECTURE.md) §10). The policy is described in ARCHITECTURE.md §8, and since [ADR 0007](./0007-gateway-class-library.md) it stays in the app while the gateway only calls it.
