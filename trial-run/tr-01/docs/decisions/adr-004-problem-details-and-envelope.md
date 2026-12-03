# ADR-004: ProblemDetails errors and a success envelope

## Context

API03 is a standard envelope (data + meta). API04 is ProblemDetails (RFC 9457).

## Decision

`SuccessEnvelopeFilter` wraps every JSON 200 and 201 body as `{ data, meta }`. `meta` carries `apiVersion`, and paging fields for lists. Every error is ProblemDetails with `traceId` and `correlationId`, written by `GlobalExceptionHandler`, the status code pages and the rate limiter.

## Consequences

- 204 responses and health endpoints carry no envelope.
- The OpenAPI document describes the inner response type, not the envelope.

## Alternatives rejected

- Plain resource body: no place for paging metadata.
- Custom error envelope: ProblemDetails is a standard that clients already parse.
