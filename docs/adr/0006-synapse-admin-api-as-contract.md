# ADR 0006: The Synapse Admin API is the contract

- **Status:** Accepted
- **Date:** 2026-11-24

## Context

Compatible servers deviate from Synapse: Tuwunel sorts the room list in the other direction (#541) and selects media for bulk deletion by upload time instead of last access (#542). Brand checks inside the shared gateway don't scale beyond the first quirk, and per-server wording in the UI grows with every server and version (SPEC.md §15, 2026-11-24).

## Decision

Treat the Synapse Admin API as the contract for every homeserver: the UI and services follow Synapse only and don't vary by server. Each server type gets its own gateway class:

- `SynapseAdminGateway` (formerly `SynapseCompatibleAdminGateway`; unrelated to the SDK-based class removed in #397) implements the contract and also serves a server of unknown brand that answers the admin API.
- `TuwunelAdminGateway` derives from it and overrides only the methods where Tuwunel deviates, either matching Synapse's result or throwing `OperationNotSupportedByHomeserverException` (a `NotSupportedException`).
- `MatrixAuthGateway` picks the class after the probe.

## Alternatives Considered

- **A decorator instead of inheritance:** rejected, because a decorator would forward every `IMatrixGateway` member to change a few.

## Consequences

Only the gateway layer knows the server type ([ARCHITECTURE.md](../../ARCHITECTURE.md) §3). Each difference the gateway can't correct but accepts is recorded in SPEC.md §10; the rules are in [AGENTS.md](../../AGENTS.md) ("Synapse Admin API as the Contract").
