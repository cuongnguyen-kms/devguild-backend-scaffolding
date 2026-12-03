# ADR-004: Success envelope and ProblemDetails errors

## Context

Clients need one predictable shape for successes and one for errors.

## Decision

Wrap JSON success bodies in `{ data, meta }` (API03). Write every error as RFC 9457 ProblemDetails with `traceId` and `correlationId` (API04).

## Consequences

One shared filter and one global exception handler produce both shapes. 204 responses, health endpoints and downloads carry no envelope.
