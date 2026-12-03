# ADR-005: Success envelope and ProblemDetails errors

## Context

Choices API03 (standard envelope) and API04 (ProblemDetails, RFC 9457).

## Decision

One endpoint filter wraps every JSON success body as `{ "data": ..., "meta": ... }`. One exception handler and the status code pages write every error as `ProblemDetails` with `traceId` and `correlationId`.

## Consequences

Clients see two shapes only. The generated OpenAPI document describes the unwrapped body type.
