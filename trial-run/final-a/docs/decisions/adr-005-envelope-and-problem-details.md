# ADR-005: Success envelope and ProblemDetails errors

## Status

Accepted

## Context

Choices API03 ("Standard envelope (data + meta)") and API04 ("ProblemDetails (RFC 9457)") apply. Clients need one success shape and one error shape.

## Decision

1. Every JSON success body is `{ "data": ..., "meta": { "apiVersion": "1" } }`. A paged list adds `page`, `pageSize` and `totalCount` to `meta`. One endpoint filter (`SuccessEnvelopeFilter`) writes it.
2. Responses 204, 304, HEAD, redirects, downloads and health endpoints carry no envelope.
3. Every error uses `ProblemDetails` with `traceId` and `correlationId`. One exception handler maps exceptions to status codes. Errors from middleware (authentication, routing, rate limiter) use the same shape through the status code pages.
4. The OpenAPI document shows the payload type of each operation, not the envelope.

## Consequences

Positive:

- Clients parse one shape per outcome.

Negative:

- The OpenAPI document does not show the envelope.

## Alternatives Considered

### Alternative 1: Plain resource body

Description: Return the resource without an envelope.

Pros:

- Simpler responses.

Cons:

- No place for paging data except headers.

### Alternative 2: Custom error envelope

Description: `{ httpStatus, errorCode, msg }`.

Pros:

- Short.

Cons:

- Not a standard.
