# SPEC-006: Verification and Report

ID: SPEC-006
Pass: sixth and last build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).
Rules applied: RULE-010, RULE-011, RULE-012

## Purpose

Complete the test suites, the coverage report, the delivery files and the documentation. Then verify every applicable checklist item and write the compliance report.

## Prerequisites

1. SPEC-005 is done: its Done-when list passes.
2. These choices have effective answers: `T01` to `T05`, `T04.UNIT`, `T04.INT`, `T04.ARCH`, `T04.E2E`, `DEV01`, `DEV03`, `P03`.

If a prerequisite is missing, stop and name the missing pass or choice in your message to the user. Do not guess a value.

## Rule: create only what does not exist

Create each item only if it does not already exist. If an item exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

### Tests

1. Unit tests with the framework `T01` and the mocking library `T02`. The sample service tests from SPEC-005 are the base. The unit test command runs them green. Create this when `T04.UNIT` = "Yes". (RULE-010#1 to RULE-010#3)
2. Integration tests that start the real application with the dependencies chosen in `T03`. They cover CRUD, authentication, the error format and migrations. Create this when `T04.INT` = "Yes". (RULE-010#7, RULE-010#8)
3. A coverage report, collected on every test run over the full suite and without generated code (such as migration files), and a CI step that publishes it as an artifact. With `T05` = "Coverage report + minimum threshold", CI fails below the threshold. Skip this item when `T05` is "None". (RULE-010#4 to RULE-010#6)
4. Conditional: protected-endpoint tests (`I02` is not "None (public API)"): no token returns 401, a missing permission returns 403, another user's or tenant's resource returns 404. Architecture tests that enforce the dependency directions (`T04.ARCH` = "Yes"). Smoke tests against a deployed environment, run by the pipeline after each deployment (`T04.E2E` = "Yes"). (RULE-010#9 to RULE-010#12)

### Delivery

5. The local environment from `DEV01`. One command starts every selected local dependency and only those. (RULE-011#1, RULE-011#2)
6. The container build from `DEV03`: multi-stage, a minimal pinned base image, a non-root user, no secrets, a build-context ignore file, and a tag with the commit SHA. CI builds it only after the build and tests pass. Skip this item when `DEV03` is "None". (RULE-011#4 to RULE-011#7)
7. The CI pipeline with these steps in order: restore in locked mode, format check, build, tests with coverage, dependency vulnerability scan, secret scan, image build. A High or Critical finding fails the build. (RULE-001#10, RULE-001#15, RULE-010#5, RULE-011#10, RULE-011#11)
8. A schedule for automated dependency updates. (RULE-011#12)
9. The README, complete: every section of the README section table in SPEC-002 of the stack folder (prerequisites, run, test, a configuration table, the project structure, naming conventions, the sample log line and the reference pattern). A new developer can run the API using only the README. (RULE-011#3, RULE-011#8)
10. The architecture document with a diagram and the key decisions as decision records, in the project's `docs/` folder. (RULE-011#9)
11. Conditional (`P03` is not "Prototype / proof of concept"): the rollout notes with migrations as a separate step before rollout, a health check that gates the rollout, and the rollback procedure; the backup frequency, retention and restore steps; the alert list with a runbook link for each critical alert. (RULE-012#1 to RULE-012#7)

### Compliance report

12. The compliance report at `docs/compliance-report.md`, written from `../../checklist/compliance-report-template.md`. Follow its rules: (RULE-012#8, RULE-012#9)
    1. Open `../../checklist/index.md`. Apply each item's Trigger to the effective answers and list the applicable items. Count them.
    2. Verify each applicable item with its "How to verify" step.
    3. Write one row per applicable item, with the result, the files and the tests.
    4. Record a not-done item with a reason. Never omit it.
    5. Check that the row count equals the count from step 1.

## Leaves behind

1. Test suites and a coverage report that run in one command and in CI.
2. A repository that a new developer starts from the README alone.
3. A compliance report that lists every applicable checklist item with its result.

## Done when

Each line is a pass/fail statement. See `../../checklist/index.md` for the item list and the area files in `../../checklist/` for the item text.

1. TST-01: the unit test command runs the sample unit tests green. This applies when `T04.UNIT` = "Yes".
2. TST-02: a coverage report is available after each CI run. This applies when `T05` is not "None".
3. TST-03: integration tests pass in CI. This applies when `T04.INT` = "Yes".
4. DEL-01: a new developer runs the API using only the README.
5. DEL-02: CI produces a tagged image, and the container runs as non-root. This applies when `DEV03` is not "None".
6. DEL-05: the README steps work on a clean machine.
7. OPS-04: the compliance report has one row for every applicable item, and the row count equals the count of applicable items.
8. Each conditional item that applies has its check: TST-04, TST-05, TST-06, SEC-08, OPS-01, OPS-02, OPS-03.
9. Every applicable MUST item is `Done`, or `Not done` with a reason in the report.

## End of the passes

This is the last pass. After it, the repository holds the sample resource, the tests and the report. Add the optional integrations (queues, cache, storage, notifications, real-time, cloud services) by following `../rules/rule-008-background-work-and-integrations.md`, then update the compliance report.
