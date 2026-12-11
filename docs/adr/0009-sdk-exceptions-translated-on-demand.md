# ADR 0009: Translate SDK exceptions only when a caller needs them

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

The gateway translates only the errors a caller has to tell apart into its own exceptions (`HomeserverNotAllowedException`, `HomeserverRateLimitedException`, `OperationNotSupportedByHomeserverException`). Other failures reach `RunGatewayCallAsync`'s general catch and the logs as `MatrixException`, `LibMatrixException` or `HttpRequestException`. Nothing in the app names or inspects them (`AppBoundaryTests`, and the app can't compile against `LibMatrix`). #642 proposed wrapping every `LibMatrix` exception in exceptions of the gateway's own.

## Decision

Don't wrap the remaining SDK exceptions now (#642, closed as not planned for now).

- Wrapping them would change no result, because every caller treats them as an ordinary failure.
- Each logged failure would show the SDK's exception, which names the `errcode`, only as the inner exception.
- It would leave the BCL exceptions (`HttpRequestException`, `InvalidDataException`, `JsonException`) as they are, so the SDK would still show through in non-JSON errors and media failures.

## When to Revisit

Translate when a caller first has to tell an SDK error apart (a message of its own for `M_FORBIDDEN`, say). The app can't name `MatrixException`, so it needs a gateway exception then: for example a `HomeserverRequestException` with the `errcode`, a nullable HTTP status (since `MatrixException` doesn't keep it), and the original as `InnerException`.

Translate in one place, not at each SDK call: an internal decorator around the `IMatrixGateway` that `MatrixAuthGateway` hands out, plus the token setup in `MatrixAuthGateway`. Then the gateways' own `M_NOT_FOUND` and rate-limit catches run first, and the compiler makes every new member pass through it.
