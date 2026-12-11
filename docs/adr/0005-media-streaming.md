# ADR 0005: Stream protected media through the app

- **Status:** Accepted
- **Date:** 2026

## Context

Media previews and downloads need the admin's access token, which must not reach the browser, and large files must not be buffered on the server.

## Decision

Stream protected media via `MatrixGatewayBase.OpenMediaAsync` (`SendUnhandledAsync` + `ResponseOwningStream`), validating the session and the media's existence before a `304`, and relaying the homeserver's `206`/`416` byte ranges directly.

## Consequences

The flow is in [ARCHITECTURE.md](../../ARCHITECTURE.md) §5 ("Authorized Media Streaming, Conditional Caching & Range Forwarding"), and the rules for changing it are in [AGENTS.md](../../AGENTS.md) ("Media Streaming").
