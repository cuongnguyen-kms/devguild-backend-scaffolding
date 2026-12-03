# Area 9: Production Readiness

This file holds checklist items OPS-01 to OPS-04. `OPS-01` to `OPS-03` apply unless the project is a prototype. `OPS-04` always applies. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `OPS-01` Has deployment and migration strategy

- Level: MUST
- Trigger: `P03` is not "Prototype / proof of concept"
- Requirement: Migrations run as a separate step before rollout. Health checks gate the rollout. The rollback procedure is documented.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  deploy job: migrate (bundle) -> deploy -> wait /health/ready -> done
  rollback = previous image tag
  ```

- How to verify: A failed deployment can be rolled back.

### `OPS-02` Has backup and restore plan

- Level: MUST
- Trigger: `P03` is not "Prototype / proof of concept"
- Requirement: Backup frequency, retention and restore steps are defined and tested once.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  RDS automated backups 7 days; restore steps in docs/runbooks/restore.md
  ```

- How to verify: A restore has been tested once.

### `OPS-03` Has alerts and runbooks

- Level: SHOULD
- Trigger: `P03` is not "Prototype / proof of concept"
- Requirement: Alerts exist for error rate, latency and health. Each critical alert links to a runbook.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Alert: 5xx > 2% for 5 min -> runbook docs/runbooks/high-error-rate.md
  ```

- How to verify: The alert list and the runbooks exist.

### `OPS-04` Has compliance report from the AI

- Level: MUST
- Trigger: Always
- Requirement: `docs/compliance-report.md` lists every applicable checklist item with its status, files and tests. An item is applicable when its Trigger in `index.md` is satisfied. The report also lists every item that is not applicable from the start, in its own table.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  | ID | Result | Files | Tests |
  | API-06 | Done | src/Acme.Orders.Api/Errors/GlobalExceptionHandler.cs | ErrorFormatTests.cs |
  ```

- How to verify: The number of rows in the main table equals the number of items whose Trigger in `index.md` is satisfied by the effective answers. The second table lists every other item.
