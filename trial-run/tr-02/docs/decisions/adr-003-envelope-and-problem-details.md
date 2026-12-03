# ADR-003: Standard envelope and ProblemDetails

Status: accepted

## Context

Choices API03 ("Standard envelope (data + meta)") and API04 ("ProblemDetails (RFC 9457)").

## Decision

Every JSON success body is `{ "data": ..., "meta": ... }`. Responses 204, 304, HEAD, redirects, downloads and health endpoints carry no envelope. Every error is a ProblemDetails body with `traceId` and `correlationId`.

## Consequences

- Clients read one shape for success and one for errors.
- The `/dev/token` endpoint (Development only) returns a plain body. It is a local tool, not part of the API contract.

## Alternatives considered

- Plain resource bodies: smaller, but no place for paging metadata.
