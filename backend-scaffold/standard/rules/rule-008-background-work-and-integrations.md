# RULE-008: Background Work and Integrations

Checklist items: INT-01, INT-02, INT-03, INT-04, INT-05, INT-06, INT-07, INT-08
Conditions: per item, see the table

## Purpose

Run background jobs and connect to messaging, external systems, cache, object storage, notifications, real-time channels and cloud services, each behind an application interface.

## Conditions per item

| Item | Condition |
|---|---|
| INT-01 | B01 is not "None" |
| INT-02 | B02 is not "None" |
| INT-03 | B03 is not "None" |
| INT-04 | B04 is not "None" |
| INT-05 | B05 is not "None" |
| INT-06 | B06 is not "None" |
| INT-07 | B07 is not "None" |
| INT-08 | B08 is not "None" |

## Rules

1. RULE-008#1 A worker of the kind chosen in B01 runs a sample job. (INT-01)
2. RULE-008#2 Each job run has its own dependency scope, writes the correlation ID to its logs and has a retry limit. (INT-01)
3. RULE-008#3 The worker stops cleanly on shutdown. (INT-01)
4. RULE-008#4 Publisher and consumer sit behind an application interface (B02). (INT-02)
5. RULE-008#5 Each message carries messageId, correlationId, type, version and occurredAt. (INT-02)
6. RULE-008#6 The consumer is idempotent. A dead-letter queue exists. A local emulator is available. (INT-02)
7. RULE-008#7 A typed client behind an interface calls each external system (B03). (INT-03)
8. RULE-008#8 Base URL and credentials come from configuration. The client sets a timeout, retries only safe calls, and uses a circuit breaker. (INT-03)
9. RULE-008#9 Provider errors are mapped to application errors. A fake implementation exists for tests. (INT-03)
10. RULE-008#10 The cache sits behind an interface (B04). (INT-04)
11. RULE-008#11 Every cache entry has an explicit TTL. (INT-04)
12. RULE-008#12 Cache keys follow the format {module}:{entity}:{id}. A write invalidates the cached value. (INT-04)
13. RULE-008#13 A file storage interface has an implementation for the chosen B05 provider. (INT-05)
14. RULE-008#14 Storage containers are private. A download uses a short-lived signed URL, issued after authorization. (INT-05)
15. RULE-008#15 Uploads are checked for size and type. (INT-05)
16. RULE-008#16 A notification sender interface exists for each channel (B06). (INT-06)
17. RULE-008#17 A background job sends notifications. Templates live outside code. Failures are retried without blocking the request. (INT-06)
18. RULE-008#18 The real-time endpoint (B07) requires authentication. (INT-07)
19. RULE-008#19 Events are filtered by user or tenant. A backplane exists when more than one instance runs. (INT-07)
20. RULE-008#20 Cloud SDKs (B08) appear only in the Infrastructure layer, behind interfaces. (INT-08)
21. RULE-008#21 Development configuration points to local emulator endpoints. (INT-08)

## How to verify

- INT-01 (MUST): the worker logs a run, and the application shuts down within the timeout.
- INT-02 (MUST): the same message delivered twice is processed once.
- INT-03 (MUST): an integration test with a fake server covers success, error and timeout.
- INT-04 (MUST): an update invalidates the cached value.
- INT-05 (MUST): a user cannot get a URL for another user's file.
- INT-06 (SHOULD): the request succeeds even when the provider is down.
- INT-07 (MUST): a client receives only its own events.
- INT-08 (MUST): the Application project has no cloud SDK reference.

## Baseline profile

- B01 = "In-process worker (hosted service)". Alternatives: Scheduler library; Queue + worker; None.
- B02 = "None", B04 = "None", B05 = "None", B06 = "None", B07 = "None". So INT-02, INT-04, INT-05, INT-06 and INT-07 do not apply at baseline. Each can be switched on with the options in `choices.md`.
- B03 = "Sample HTTP client integration". Alternatives: Specific providers; None.
- B08 = "AWS-compatible behind interfaces". Alternatives: Azure; GCP; None.
