# ADR 0002: Browser-bound cookie bridge

- **Status:** Accepted
- **Date:** 2026

## Context

Blazor Interactive Server sessions live in a SignalR circuit, while the media endpoints (`MediaController`) are plain HTTP requests that need an ASP.NET Core authentication cookie. A circuit can't set a cookie itself.

## Decision

Synchronize Blazor Interactive Server sessions with ASP.NET Core MVC auth cookies via a 60 s single-use, antiforgery-bound `SessionBridgeService` (`POST /Auth/SignIn`), never passing secrets or bridge keys in URLs.

## Consequences

The flow is in [ARCHITECTURE.md](../../ARCHITECTURE.md) §5 ("Login, SSRF-Checked Discovery & Browser-Bound Cookie Bridge"), and the rules for changing it are in [AGENTS.md](../../AGENTS.md) ("Cookie Bridge").
