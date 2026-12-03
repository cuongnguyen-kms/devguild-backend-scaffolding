# ADR-005: Success envelope and ProblemDetails errors

## Status

Accepted.

## Context

Choices `API03 = "Standard envelope (data + meta)"` and `API04 = "ProblemDetails (RFC 9457)"`. Clients need one success shape and one error shape.

## Decision

One endpoint filter wraps every JSON success body as `{ "data": ..., "meta": { "apiVersion": "1" } }`. Collection responses add `page`, `pageSize` and `totalCount` to `meta`. Responses 204, 304, HEAD, redirects, downloads and health endpoints carry no envelope. Every error is `ProblemDetails` with `traceId` and `correlationId`. A validation failure adds an `errors` object per field.

## Consequences

1. The OpenAPI document shows the payload type of each operation, not the envelope.
2. Errors written by middleware (401, 403, 404, 405, 415, 429) use the same shape as errors from the exception handler.

## Alternatives rejected

1. Plain resource bodies: no place for paging data.
2. A custom error envelope: ProblemDetails is a standard that clients already understand.
