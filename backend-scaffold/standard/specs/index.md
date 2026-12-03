# Specs Index

This folder holds the six build passes. Run them in numeric order. Each pass states the previous pass as its prerequisite. Language-specific commands and file names are in the stack folder for the chosen language (for the baseline: `../stack-dotnet/`).

| ID | Topic | File | Prerequisites |
|---|---|---|---|
| SPEC-001 | Repository and solution | spec-001-repository-and-solution.md | Effective answers for the choices it names |
| SPEC-002 | Service | spec-002-service.md | SPEC-001 |
| SPEC-003 | Cross-cutting concerns | spec-003-cross-cutting-concerns.md | SPEC-002 |
| SPEC-004 | Data access | spec-004-data-access.md | SPEC-003 |
| SPEC-005 | Sample resource | spec-005-sample-resource.md | SPEC-004 |
| SPEC-006 | Verification and report | spec-006-verification-and-report.md | SPEC-005 |

## Contract C5 (build passes)

1. A spec ID has the format `SPEC-nnn`. The file is `spec-nnn-<topic>.md`, in this folder.
2. Each spec states four sections, in this order: Prerequisites, Items created, Leaves behind, Done when.
3. Every spec after SPEC-001 states the stop rule: if a prerequisite is missing, stop and name the missing pass or choice.
4. Every spec states the rule that an item is created only if it does not already exist.
5. Each line in a Done-when list is a pass/fail statement tied to a checklist item ID.
6. Later units may add specs. They never change an existing ID.

## Rules and items by pass

| Spec | Rules applied | Main checklist items |
|---|---|---|
| SPEC-001 | RULE-001, RULE-002 | CB-01 to CB-08 |
| SPEC-002 | RULE-001, RULE-002 | CB-02, CB-03, CB-04, OBS-04 |
| SPEC-003 | RULE-002, RULE-003, RULE-004, RULE-005, RULE-006, RULE-009 | API-02, API-03, API-05, API-06, API-07, API-11, API-12, API-13, SEC-01, SEC-02, SEC-05, OBS-01, OBS-02, OBS-03, OBS-05, OBS-06 |
| SPEC-004 | RULE-007 | DAT-01 to DAT-06 |
| SPEC-005 | RULE-003, RULE-005, RULE-007 | API-01, API-04, API-08, API-09, API-14, API-15 |
| SPEC-006 | RULE-010, RULE-011, RULE-012 | TST-01, TST-02, TST-03, DEL-01, DEL-02, DEL-05, OPS-04 |

## Optional items

Queues, cache, storage, notifications, real-time, tenancy, idempotency and audit are conditional. The pass that owns each one lists it as a conditional item with its condition. The integration items of RULE-008 (INT-01 to INT-08) are described in "Integration items" below.

## Integration items

1. The integration items have no spec of their own. Build each applicable one (see `../../checklist/index.md` for the trigger) after SPEC-005 is done and before the compliance report of SPEC-006 is written.
2. For each applicable item, follow its Requirement in `../../checklist/05-background-work-and-integrations.md`. That file says in which layer each item is built (heading "Where the items are built"). Use the example of the stack folder only as an illustration.
3. At baseline, INT-01, INT-03 and INT-08 apply (B01, B03 and B08 default to a value other than "None"). Build them.
4. Add the settings keys of each item to the base configuration file and to the README configuration table.
5. Verify each item with its "How to verify" step, and record it in the compliance report.
