# RULE-010: Testing

Checklist items: TST-01, TST-02, TST-03, TST-04, TST-05, TST-06
Conditions: per item, see the table

## Purpose

Scaffold the test projects, the coverage report and the test types the team selected.

## Conditions per item

| Item | Condition |
|---|---|
| TST-01 | T04.UNIT = "Yes" |
| TST-02 | T05 is not "None" |
| TST-03 | T04.INT = "Yes" |
| TST-04 | I02 is not "None (public API)" |
| TST-05 | T04.ARCH = "Yes" |
| TST-06 | T04.E2E = "Yes" |

## Rules

1. RULE-010#1 Unit test projects use the framework (T01) and the mocking library (T02). (TST-01)
2. RULE-010#2 Sample unit tests cover the sample CRUD service: success and each business rule. (TST-01)
3. RULE-010#3 The unit test command runs the samples green. (TST-01)
4. RULE-010#4 Coverage is collected on every test run. (TST-02)
5. RULE-010#5 CI publishes the coverage report as an artifact. (TST-02)
6. RULE-010#6 With T05 = "Coverage report + minimum threshold", CI fails below the threshold. (TST-02)
7. RULE-010#7 Integration tests start the real application with the dependencies chosen in T03. (TST-03)
8. RULE-010#8 Integration tests cover CRUD, authentication, the error format and migrations. (TST-03)
9. RULE-010#9 For each protected endpoint, tests cover: no token returns 401, a missing permission returns 403, another user's or tenant's resource returns 404. (TST-04)
10. RULE-010#10 Architecture tests enforce the dependency rules of RULE-001#3 to RULE-001#5. (TST-05)
11. RULE-010#11 End-to-end smoke tests cover the critical journeys against a deployed environment. (TST-06)
12. RULE-010#12 The pipeline runs the smoke tests after each deployment. (TST-06)

## How to verify

- TST-01 (MUST): the unit test command runs the sample unit tests green.
- TST-02 (MUST): a coverage report is available after each CI run.
- TST-03 (MUST): integration tests pass in CI.
- TST-04 (MUST): all three cases are covered for the sample CRUD.
- TST-05 (MUST): adding a forbidden reference fails the test.
- TST-06 (SHOULD): smoke tests run in the pipeline after deploy.

## Baseline profile

- T01 and T02 baselines are the first options in `choices.md`. T03 = "Testcontainers". Alternatives: In-memory fakes; Shared test environment.
- T04.UNIT = "Yes", T04.INT = "Yes", T04.ARCH = "No", T04.E2E = "No". So TST-05 and TST-06 do not apply at baseline.
- T05 = "Coverage report". Alternatives: Coverage report + minimum threshold; None (then TST-02 does not apply).
