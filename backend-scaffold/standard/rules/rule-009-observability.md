# RULE-009: Observability

Checklist items: OBS-01, OBS-02, OBS-03, OBS-04, OBS-05, OBS-06, SEC-05
Conditions: per item, see the table

## Purpose

Make the running service visible: structured logs without sensitive data, correlation IDs, health checks, traces and metrics, and a clean shutdown.

## Conditions per item

| Item | Condition |
|---|---|
| OBS-01 | Always |
| OBS-02 | Always |
| OBS-03 | Always |
| OBS-04 | Always |
| OBS-05 | O02 is not "None for now" |
| OBS-06 | Always |
| SEC-05 | Always |

## Rules

1. RULE-009#1 Application code logs only through the logging interface of the framework. (OBS-01)
2. RULE-009#2 The provider (O01) is configured once, at startup. (OBS-01)
3. RULE-009#3 Log messages use structured templates with named values, never string interpolation. (OBS-01)
4. RULE-009#4 A middleware reads the correlation header (O03) or generates a value. (OBS-02)
5. RULE-009#5 The correlation ID is added to the log scope, returned in the response, forwarded on outbound HTTP calls and messages, and included in error responses. (OBS-02)
6. RULE-009#6 Outside Development, logs are JSON. (OBS-03)
7. RULE-009#7 Each log entry has timestamp, level, message, correlationId, traceId, userId, environment and version. (OBS-03)
8. RULE-009#8 Framework log noise is set to Warning. (OBS-03)
9. RULE-009#9 The README shows a sample log line with all these fields. (OBS-03)
10. RULE-009#10 Health endpoints follow O04: a liveness check that tests the process only, and a readiness check that tests the database and other dependencies. (OBS-04)
11. RULE-009#11 Detailed health output goes only to internal callers. (OBS-04)
12. RULE-009#12 Tracing and metrics (O02) cover incoming HTTP, outgoing HTTP and database calls. (OBS-05)
13. RULE-009#13 The exporter is set by configuration. (OBS-05)
14. RULE-009#14 A cancellation token is passed through every asynchronous call. (OBS-06)
15. RULE-009#15 A shutdown timeout is configured. In-flight work completes or stops safely. (OBS-06)
16. RULE-009#16 The build or analysis fails when a cancellation token is not forwarded. (OBS-06)
17. RULE-009#17 Passwords, tokens, Authorization headers and personal data fields are never logged in clear text. They are masked. (SEC-05)
18. RULE-009#18 Request and response bodies are not logged by default. Authorization and cookie headers are excluded from HTTP logs. (SEC-05)

## How to verify

- OBS-01 (MUST): no direct provider or console calls exist outside startup.
- OBS-02 (MUST): a test sends an ID in the request and finds it in the response header and in the log entries.
- OBS-03 (MUST): the sample log line in the README shows all fields.
- OBS-04 (MUST): with the database down, readiness returns 503 and liveness returns 200.
- OBS-05 (MUST): one request shows a trace with HTTP and database spans.
- OBS-06 (MUST): the build fails when a cancellation token is not forwarded.
- SEC-05 (MUST): a test logs an object with an email address, and the output shows a mask.

## Baseline profile

- O01 = "Serilog". Alternatives: NLog; Framework built-in; Logback / Log4j2; Pino / Winston; structlog; zap / slog; Other.
- O02 = "OpenTelemetry (OTLP)". Alternatives: AWS CloudWatch; Prometheus + Grafana; Datadog; None for now (then OBS-05 does not apply).
- O03 = "X-Correlation-ID". Alternatives: X-Request-ID; W3C traceparent only.
- O04 = "Liveness + readiness". Alternative: Single /health endpoint.
