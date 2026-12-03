# RULE-012: Production Readiness

Checklist items: OPS-01, OPS-02, OPS-03, OPS-04
Conditions: per item, see the table

## Purpose

Prepare the deployment, backup, alerting and reporting needed to run the service in production.

## Conditions per item

| Item | Condition |
|---|---|
| OPS-01 | P03 is not "Prototype / proof of concept" |
| OPS-02 | P03 is not "Prototype / proof of concept" |
| OPS-03 | P03 is not "Prototype / proof of concept" |
| OPS-04 | Always |

## Rules

1. RULE-012#1 Migrations run as a separate step before rollout. (OPS-01)
2. RULE-012#2 A health check gates the rollout. (OPS-01)
3. RULE-012#3 The rollback procedure is documented, for example by redeploying the previous image tag. (OPS-01)
4. RULE-012#4 The backup frequency, the retention period and the restore steps are defined. (OPS-02)
5. RULE-012#5 A restore has been tested once. (OPS-02)
6. RULE-012#6 Alerts exist for error rate, latency and health. (OPS-03)
7. RULE-012#7 Each critical alert links to a runbook. (OPS-03)
8. RULE-012#8 A compliance report lists every applicable checklist item with its status, files and tests. (OPS-04)
9. RULE-012#9 The report has one row for each item that applies, using `backend-scaffold/checklist/compliance-report-template.md`. (OPS-04)

## How to verify

- OPS-01 (MUST): a failed deployment can be rolled back.
- OPS-02 (MUST): the restore has been tested once.
- OPS-03 (SHOULD): the alert list and the runbooks exist.
- OPS-04 (MUST): the report covers every item that applies.

## Baseline profile

- P03 has no default. Ask the user. With "Prototype / proof of concept", OPS-01, OPS-02 and OPS-03 do not apply. Other options: MVP; Production launch; Mature production system; Migration / modernization.
