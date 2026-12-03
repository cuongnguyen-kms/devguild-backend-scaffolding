# Rules Index

This folder holds twelve rules. Each rule explains a group of checklist items as pass/fail statements. Each rule states the items it covers and the conditions under which they apply.

| ID | Topic | File | Checklist items |
|---|---|---|---|
| RULE-001 | Codebase conventions | rule-001-codebase-conventions.md | CB-01, CB-02, CB-03, CB-06, CB-07, CB-08 |
| RULE-002 | Configuration and secrets | rule-002-configuration-and-secrets.md | CB-04, CB-05, SEC-04 |
| RULE-003 | API design | rule-003-api-design.md | API-01, API-02, API-03, API-09, API-14, API-15, API-16 |
| RULE-004 | Response and error format | rule-004-response-and-error-format.md | API-05, API-06, API-07 |
| RULE-005 | Request handling | rule-005-request-handling.md | API-04, API-08, API-10, API-11, API-12, API-13 |
| RULE-006 | Authentication and authorization | rule-006-authentication-and-authorization.md | SEC-01, SEC-02, SEC-03, SEC-06, SEC-07 |
| RULE-007 | Data access | rule-007-data-access.md | DAT-01, DAT-02, DAT-03, DAT-04, DAT-05, DAT-06 |
| RULE-008 | Background work and integrations | rule-008-background-work-and-integrations.md | INT-01, INT-02, INT-03, INT-04, INT-05, INT-06, INT-07, INT-08 |
| RULE-009 | Observability | rule-009-observability.md | OBS-01, OBS-02, OBS-03, OBS-04, OBS-05, OBS-06, SEC-05 |
| RULE-010 | Testing | rule-010-testing.md | TST-01, TST-02, TST-03, TST-04, TST-05, TST-06 |
| RULE-011 | Build and delivery | rule-011-build-and-delivery.md | DEL-01, DEL-02, DEL-05, SEC-08 |
| RULE-012 | Production readiness | rule-012-production-readiness.md | OPS-01, OPS-02, OPS-03, OPS-04 |

## Contract C3 (IDs)

1. Assign each rule ID and each rule statement ID (`RULE-nnn#n`) once.
2. Never reuse or renumber an ID.
3. Rename or remove an ID only with a recorded decision.
4. Later units may add items. They never change an existing ID.
5. `DEL-03` and `DEL-04` do not exist in the checklist. Do not create them.
