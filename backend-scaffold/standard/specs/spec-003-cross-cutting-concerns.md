# SPEC-003: Cross-Cutting Concerns

ID: SPEC-003
Pass: third build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).
Rules applied: RULE-002, RULE-003, RULE-004, RULE-005, RULE-006, RULE-009

## Purpose

Add everything every endpoint shares: the request pipeline, response and error format, validation, security, API versioning and documentation, logging, correlation, health, tracing and shutdown. No feature endpoint exists yet.

## Prerequisites

1. SPEC-002 is done: its Done-when list passes.
2. These choices have effective answers: `API01` to `API07` (with its sub-choices), `API10`, `A03`, `I01`, `I02`, `I03`, `I04`, `SEC03`, `SEC04`, `O01` to `O04`.

If a prerequisite is missing, stop and name the missing pass or choice in your message to the user. Do not guess a value.

## Rule: create only what does not exist

Create each item only if it does not already exist. If an item exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

Create the items in this order. Each group names the rules it follows.

Pass order and builds: write the code of the passes in order, and build and run the checks that need only the code of the passes so far after each pass. Checks that need the finished data model wait until the last code pass (SPEC-005) is written. They are the migration, the database checks and the tests that use a database. The migration tool needs the whole model, so create the migrations once, after the last code pass. The stack folder says which checks run per pass and which wait.

### Request pipeline

1. One request pipeline in the Api layer, with the components in this order: correlation, error handling, HTTPS and security headers, cross-origin policy, authentication, rate limiting, authorization. Rate limiting comes after authentication so that it can partition by user. (RULE-009#4, RULE-004#8, RULE-005#16)
2. A correlation component. It reads the header named in `O03` or generates a value, puts it in the log scope, returns it in the response, forwards it on outbound calls, and includes it in error bodies. (RULE-009#4, RULE-009#5)
3. A global error handler. It maps not found to 404, conflict to 409, validation to 400 and any other exception to 500 with a generic message. It logs each error once with the correlation ID. Outside Development it hides stack traces, SQL and internal messages. (RULE-004#8 to RULE-004#10)

### Response and error format

4. One shared helper or filter that writes every JSON success response in the format of `API03`. It adds a Location header to 201. It adds no envelope to 204, 304, HEAD, redirects, downloads or health endpoints. (RULE-004#1 to RULE-004#4)
5. One error format, per `API04`, used for 400 (with field errors), 401, 403, 404 (including unknown routes), 405, 409, 412, 415, 429 and 500. Every error body carries a trace ID and a correlation ID. Errors raised by pipeline components use the same format. (RULE-004#5 to RULE-004#7)

### Request handling

6. Request validation with the library chosen in `API06`. A failed validation returns 400 in the error format with errors listed per field. (RULE-005#1, RULE-005#2)
7. The mapping approach chosen in `A03`, with the direction request type, command, entity, response type. No entity leaves the API. (RULE-005#4, RULE-005#5)
8. Security headers and limits: redirect HTTP to HTTPS and send HSTS outside Development, `X-Content-Type-Options: nosniff`, `Cache-Control: no-store` on authenticated responses, a maximum request body size (413 when exceeded) and a request timeout. (RULE-005#16 to RULE-005#19)

### API versioning and documentation

9. Versioning per `API02`, with the first version in place. Every response reports the API version. When a version is marked deprecated, its responses carry Deprecation and Sunset headers. When no version is deprecated, there is nothing to build for the headers in this pass, and the headers are not a failed check. (RULE-003#4 to RULE-003#6)
10. When `API01` is "REST" or "REST + gRPC": one OpenAPI document per API version, as chosen in `API05`. Each document declares the security scheme and the error responses. The documentation page has a version selector and is disabled in Production unless approved. (RULE-003#7 to RULE-003#10)
11. Paging, filtering and sorting support for collection endpoints when `API07.PAG` or `API07.FLT` is "Yes": the style from `API08`, a default page size of 20, a maximum of 100, a stable order with the ID as tie-break, and allow-listed filter and sort fields. (RULE-003#11 to RULE-003#13)

### Security

12. Authentication per `I01`. Token settings (for example authority and audience) come from configuration. Every endpoint requires authentication by default. A missing, expired or wrong-audience token returns 401. A development token mechanism exists for local use only. (RULE-006#1 to RULE-006#5)
13. Authorization per `I02`. The default policy requires an authenticated user. Permissions are constants in one place, one policy per permission. A missing permission returns 403, and another user's resource returns 404. (RULE-006#6 to RULE-006#10)
14. Rate limiting per user or client, and per IP address for anonymous callers, with limits from configuration. Over the limit returns 429 with a Retry-After header. The health endpoints are exempt from the limiter, so that a probe is never rejected. Create this when `API07.RATE` is "Yes". (RULE-005#11 to RULE-005#13)
15. A cross-origin policy with an explicit list of allowed origins from configuration, and never any origin together with credentials. Create this when `API07.CORS` is "Yes". (RULE-005#14, RULE-005#15)

### Observability

16. Application code logs only through the logging interface of the framework. The provider from `O01` is configured once at startup. Messages use structured templates with named values. (RULE-009#1 to RULE-009#3)
17. Outside Development, logs are JSON. Each entry has timestamp, level, message, correlationId, traceId, userId, environment and version. Framework log noise is set to Warning. The README shows a sample log line with all these fields. (RULE-009#6 to RULE-009#9)
18. Masking: passwords, tokens, Authorization headers and personal data fields are masked in logs. Request and response bodies are not logged by default. Authorization and cookie headers are excluded from HTTP logs. (RULE-009#17, RULE-009#18)
19. Health endpoints per `O04`: liveness tests the process only, readiness tests the database and other dependencies. Detailed output goes only to internal callers. (RULE-009#10, RULE-009#11)
20. Tracing and metrics per `O02`, covering incoming HTTP, outgoing HTTP and database calls, with the exporter set by configuration. Create this unless `O02` is "None for now". (RULE-009#12, RULE-009#13)
21. A shutdown timeout in configuration. A cancellation token is passed through every asynchronous call. The build or analysis fails when a token is not forwarded. (RULE-009#14 to RULE-009#16)

### Conditional items

Create each only if its condition holds and it does not already exist.

22. Idempotency (`API07.IDEM` = "Yes"): an Idempotency-Key component that stores the key, a hash of the request and the response for 24 hours. The header is optional: a request without it runs normally and nothing is stored. The component reads the request body after binding to hash it, so the request body must be readable twice. (RULE-005#6 to RULE-005#10; API-10)
    1. Pass order. The store is a table in the database, and SPEC-004 creates the database access. In this pass write the component and the interface of the store only. Write the table, its migration and the store implementation in SPEC-004, and run the idempotency check (API-10) after SPEC-005 has a create endpoint.
    2. The hash of the request is the hash (SHA-256, hex) of the HTTP method, the path and the body bytes, joined in this order with a newline between them.
    3. A stored record has one of two states. `in progress` is written before the handler runs, and it holds no response. `completed` is written after the handler returns, and it holds the status code, the headers to replay and the body.
    4. A replay of a `completed` record with the same hash returns the stored response. A `completed` or `in progress` record with a different hash returns 422. A request that finds an `in progress` record with the same hash returns 409.
    5. A record whose handler failed is deleted, so the client can retry with the same key.
    6. The key is scoped to the calling user. The stored key is the user ID and the header value together, so two users who send the same header value never share a record or a replay.
    7. The header is optional. A request without it runs normally and stores nothing. The component needs the request body after it is bound, so the request body must be readable twice for a request that carries the header (buffering), and the buffering step sits in the pipeline before the endpoint runs.
23. Service authentication (`I03` is not "Not needed"): the mechanism from `I03`, credentials from the secret store, one policy per service scope. A call without credentials returns 401. (RULE-006#11 to RULE-006#14; SEC-03)
24. Tenancy (`I04` is not "No"): the tenant comes from a validated token claim, never from a client header. Every query, cache key, file path and background job is scoped to the tenant. (RULE-006#15, RULE-006#16; SEC-06)
25. Audit trail (`SEC04` = "Yes"): an audit event for each create, update and delete, written in the same transaction as the change, in an append-only store. SPEC-004 adds the store. (RULE-006#17, RULE-006#18; SEC-07)
26. Contract-first (`API09` = "Contract-first (OpenAPI spec written first)" with REST): the specification is kept in the repository, server interfaces and types are generated from it, and CI fails when the API and the specification differ. (RULE-003#23 to RULE-003#26; API-16)

## Leaves behind

1. A pipeline that gives every request a correlation ID, one success format and one error format.
2. Authentication and authorization that deny by default.
3. Logs, health, traces and shutdown handling that later passes reuse without change.
4. Versioned API documentation with no feature endpoints.

## Done when

Each line is a pass/fail statement. See `../../checklist/index.md` for the item list and the area files in `../../checklist/` for the item text.

1. API-02: the versioned path works, and the response carries the supported-versions header.
2. API-03: the documentation page lists every endpoint of each version. This applies when `API01` is "REST" or "REST + gRPC".
3. API-05: every JSON success response has the same shape, and 204 responses have no body.
4. API-06: each error status code returns the same JSON shape with a trace ID and a correlation ID.
5. API-07: a thrown test exception returns a 500 with a safe body and writes one error log entry.
6. API-11: a test that exceeds the rate limit receives 429. This applies when `API07.RATE` is "Yes".
7. API-12: a request from an unlisted origin gets no cross-origin headers. This applies when `API07.CORS` is "Yes".
8. API-13: an oversized body returns 413, and a test finds the security headers.
9. SEC-01: no token returns 401, and an expired or wrong-audience token returns 401. This applies when `I01` is not "No user login".
10. SEC-02: a missing permission returns 403, and another user's resource returns 404. This applies when `I02` is not "None (public API)".
11. SEC-05: a test logs an object with an email address, and the output shows a mask.
12. OBS-01: no direct provider or console calls exist outside startup.
13. OBS-02: a test sends an ID in the request and finds it in the response header and in the log entries.
14. OBS-03: the sample log line in the README shows all fields.
15. OBS-05: one request shows a trace with HTTP and database spans. This applies when `O02` is not "None for now".
16. OBS-06: the build fails when a cancellation token is not forwarded.
17. OBS-04 (readiness part): with the database down, readiness returns 503 and liveness returns 200.
18. Each conditional item that applies has its check from items 22 to 26: API-10 (checked after SPEC-005, see item 22), SEC-03, SEC-06, SEC-07, API-16.

API-09 (collections) is checked in SPEC-005, where the first collection endpoint exists. API-14 and API-15 are checked there too. API-10 (idempotency) is checked there as well, because it needs the store from SPEC-004 and a create endpoint.

## Next pass

SPEC-004 adds data access. It states this pass as its prerequisite.
