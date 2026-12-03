# RULE-005: Request Handling

Checklist items: API-04, API-08, API-10, API-11, API-12, API-13
Conditions: per item, see the table

## Purpose

Validate input, map between layers, protect high-impact operations, limit traffic, control cross-origin access and set transport and request limits.

## Conditions per item

| Item | Condition |
|---|---|
| API-04 | Always |
| API-08 | Always |
| API-10 | API07.IDEM = "Yes" |
| API-11 | API07.RATE = "Yes" |
| API-12 | API07.CORS = "Yes" |
| API-13 | Always |

## Rules

1. RULE-005#1 Every request type is validated with the library chosen in API06 before it reaches business logic. (API-04)
2. RULE-005#2 A validation failure returns 400 in the error format of RULE-004, with errors listed per field. (API-04)
3. RULE-005#3 The domain also enforces the business rules. (API-04)
4. RULE-005#4 Data moves request type, then command, then entity, then response type, using the mapping approach chosen in A03. (API-08)
5. RULE-005#5 No entity is returned from the API. No domain entity type appears in the OpenAPI schemas. (API-08)
6. RULE-005#6 High-impact endpoints (for example payment or booking creation) accept an Idempotency-Key header. (API-10)
7. RULE-005#7 The service stores the key, a hash of the request and the response, for 24 hours by default. (API-10)
8. RULE-005#8 A replay with the same key and the same request returns the stored response and creates nothing new. (API-10)
9. RULE-005#9 The same key with a different request body returns 422. (API-10)
10. RULE-005#10 A concurrent duplicate request returns 409. (API-10)
11. RULE-005#11 Rate limits apply per user or client, and per IP address for anonymous callers. (API-11)
12. RULE-005#12 The limits come from configuration. (API-11)
13. RULE-005#13 A request over the limit returns 429 with a Retry-After header in the error format of RULE-004. (API-11)
14. RULE-005#14 Allowed origins are listed explicitly in configuration. (API-12)
15. RULE-005#15 The service never allows any origin together with credentials. (API-12)
16. RULE-005#16 The service redirects HTTP to HTTPS and sends an HSTS header outside Development. (API-13)
17. RULE-005#17 Responses carry X-Content-Type-Options: nosniff. (API-13)
18. RULE-005#18 Authenticated responses carry Cache-Control: no-store. (API-13)
19. RULE-005#19 A maximum request body size and a request timeout are configured. An oversized body returns 413. (API-13)

## How to verify

- API-04 (MUST): an invalid request returns 400 with an error entry for the failing field.
- API-08 (MUST): no domain entity type appears in the OpenAPI schemas.
- API-10 (MUST): tests cover replay, mismatched body and concurrent duplicate.
- API-11 (MUST): a test that exceeds the limit receives 429.
- API-12 (MUST): a request from an unlisted origin gets no CORS headers.
- API-13 (MUST): an oversized body returns 413, and an integration test finds the headers.

## Baseline profile

- API06 = "FluentValidation". Alternatives: Framework built-in validation; Bean Validation (Jakarta); class-validator / Zod; Pydantic; Other.
- A03 = "Source-generated mapper (Mapperly / MapStruct)". Alternatives: Manual mapping; Reflection-based mapper; Recommend for me.
- API07.IDEM, API07.RATE and API07.CORS = "Yes". Each can be "No"; then API-10, API-11 or API-12 respectively does not apply.
