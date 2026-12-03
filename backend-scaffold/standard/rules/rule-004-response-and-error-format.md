# RULE-004: Response and Error Format

Checklist items: API-05, API-06, API-07
Conditions: Always

## Purpose

Give every success response and every error response one shape, and handle every exception in one place.

## Rules

1. RULE-004#1 Every successful response that has a JSON body uses the format chosen in API03. (API-05)
2. RULE-004#2 A shared helper or filter produces that format. No endpoint builds it by hand. (API-05)
3. RULE-004#3 A 201 response uses the format and adds a Location header. (API-05)
4. RULE-004#4 These responses carry no envelope: 204, 304, HEAD, redirects (302, 307), file or stream downloads, and health endpoints. A 204 response has no body. (API-05)
5. RULE-004#5 Every error response uses the format chosen in API04. This covers 400 (with field errors), 401, 403, 404 (including unknown routes), 405, 409, 412, 415, 429 and 500. (API-06)
6. RULE-004#6 Every error response carries a trace ID and a correlation ID. (API-06)
7. RULE-004#7 Errors raised by middleware (authentication, routing, rate limiter) use the same format. (API-06)
8. RULE-004#8 One global handler maps exception types to status codes: not found to 404, conflict to 409, validation to 400, any other exception to 500 with a generic message. (API-07)
9. RULE-004#9 The global handler logs each error once, with the correlation ID. (API-07)
10. RULE-004#10 Outside Development, error bodies hide stack traces, SQL and internal messages. (API-07)

## How to verify

- API-05 (MUST): a contract test checks that every JSON success response has the same shape and that 204 responses have no body.
- API-06 (MUST): tests hit each status code and assert the same JSON shape.
- API-07 (MUST): a thrown test exception returns a 500 with a safe body and writes one error log entry.

## Baseline profile

- API03 = "Standard envelope (data + meta)". Alternatives: Plain resource body; Existing contract. With another choice, RULE-004#1 to RULE-004#3 apply to that shape.
- API04 = "ProblemDetails (RFC 9457)". Alternatives: Custom error envelope; Existing contract.
- O03 = "X-Correlation-ID" names the correlation ID header, see RULE-009.

Example (language-specific, not a rule), error body at baseline:

```json
{
  "type": "https://errors.example.com/validation",
  "title": "Validation failed",
  "status": 400,
  "traceId": "00-4bf9...",
  "correlationId": "c-7f3a...",
  "errors": { "name": ["Name is required"] }
}
```
