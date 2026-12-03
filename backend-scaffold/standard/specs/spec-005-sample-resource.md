# SPEC-005: Sample Resource

ID: SPEC-005
Pass: fifth build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).
Rules applied: RULE-003, RULE-005, RULE-007

## Purpose

Build one complete resource through every layer. It is the reference pattern for all later features. The sample resource is the first module of choice `A02`. Write its name as `<Module>`. This pass is the last code pass: create the migrations for all passes after it (see the pass order in SPEC-003).

## Prerequisites

1. SPEC-004 is done: its Done-when list passes.
2. `A02` has an effective answer. It has no default, so it was asked of the user.
3. `API08`, `API10`, `A03`, `API07.PAG` and `API07.FLT` have effective answers.

If a prerequisite is missing, stop and name the missing pass or choice in your message to the user. Do not guess a value.

## Rule: create only what does not exist

Create each item only if it does not already exist. If an item exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

1. An entity `<Module>` in the Domain layer, based on the base entity from SPEC-004. It has a few typed fields, including one field with a unique constraint and at least one business rule that the domain enforces. (RULE-005#3)
2. A repository interface in the Application layer, and its implementation in the Infrastructure layer, built on the data-access base. The interface has one search operation for the List endpoint: it takes the owner, the filter values and the sort, and returns one page and the total count. (RULE-007#1, RULE-007#4)
3. A migration that creates the table, with primary key, NOT NULL, maximum lengths and the unique index. Add the sample rows to the seeder. (RULE-007#13)
4. Request types, response types and commands for Create, Get by ID, List, Update and Delete, with the mapping from `A03`. No entity is returned from the API. (RULE-005#4, RULE-005#5)
5. Validators for every request type, using the library from `API06`. (RULE-005#1, RULE-005#2)
6. An application service with the five operations. Each operation passes through every layer. (RULE-003#1, RULE-003#2)
7. The endpoints. Resource names are plural nouns in the style of `API10`, with no verbs in paths. IDs go in the path, and filters go in the query string. (RULE-003#14 to RULE-003#17)
8. Status codes as follows: list 200; get by ID 200 or 404; create 201 with a Location header, or 400, 409; update 200 with the updated resource, or 400, 404, 409, 412 (412 when the `If-Match` value does not match the stored version); delete 204 or 404. No response returns 200 with an error in the body. A 405 response includes an Allow header. (RULE-003#18 to RULE-003#22)
9. The List operation calls the search operation of the sample repository (item 2): filter by owner and by the allow-listed fields, sort by an allow-listed field. It has paging, filtering and sorting: the style from `API08`, a default page size of 20, a maximum of 100, a stable order with the ID as tie-break, and allow-listed filter and sort fields. The `sort` query parameter holds one field name, and a leading minus sign (`-field`) means descending order (see `API-09` in `../../checklist/02-api.md`). An unknown field returns 400, and a page size above the maximum returns 400. (RULE-003#11 to RULE-003#13)
10. Permissions for the resource: one constant and one policy per permission, ownership or tenant checks in the handlers. (RULE-006#8, RULE-006#9)
11. Unit tests of the application service: success and each business rule.
12. Integration tests for all five operations that assert the status code and the Location header, plus tests for 400, 401, 403, 404, 409 and the page-size and sort-field limits.
13. The README section "Reference pattern" that names this resource as the reference pattern and lists the steps to add the next feature. It is a row of the README section table in the stack folder (SPEC-002), written in this pass.
14. Conditional: the idempotency key on the create endpoint when `API07.IDEM` = "Yes"; the contract entry in the specification when `API09` is contract-first.

## Leaves behind

1. One working resource that a developer copies to add the next feature.
2. Tests that prove the pipeline from SPEC-003 and the data access from SPEC-004 work end to end.
3. The checks for the stale update and duplicate insert that SPEC-004 defers to this pass.

## Done when

Each line is a pass/fail statement. See `../../checklist/index.md` for the item list and the area files in `../../checklist/` for the item text.

1. API-01: all five operations pass integration tests, and each passes through every layer.
2. API-04: an invalid request returns 400 with an error entry for the failing field.
3. API-08: no domain entity type appears in the OpenAPI schemas.
4. API-09: tests cover the maximum page size and an unknown sort field. This applies when `API07.PAG` or `API07.FLT` is "Yes".
5. API-14: a route review of the OpenAPI document finds no verbs, only plural nouns and one naming style. This applies when `API01` is "REST" or "REST + gRPC".
6. API-15: integration tests assert the status code and the Location header for every sample operation. This applies when `API01` is "REST" or "REST + gRPC".
7. DAT-01: the sample operations use the data-access base.
8. DAT-02: switching the provider in configuration changes nothing outside Infrastructure (when `D01` is "Provider-neutral (PostgreSQL by default)").
9. DAT-03: the migration for `<Module>` applies to an empty database.
10. DAT-04: a stale update returns 409, and the audit fields are filled on insert and update.
11. DAT-05: a duplicate insert on the unique field returns 409 from the database constraint (when `D01` is not "MongoDB" and not "DynamoDB").
12. DAT-06: running the seeder twice leaves the sample rows unchanged.
13. API-02, API-03, API-05, API-06 and API-07 are built in SPEC-003. Re-check them on the sample resource now that real endpoints exist:
    1. API-02: the versioned path of each sample endpoint works.
    2. API-03: the documentation page lists the five sample endpoints.
    3. API-05: every JSON success response of the sample endpoints uses the success format.
    4. API-06: a 400, 404 and 409 from the sample endpoints use the error format.
    5. API-07: a forced exception in a sample handler returns a safe 500.
14. API-10: the idempotency check of SPEC-003 item 22, run on the create endpoint (when `API07.IDEM` = "Yes"). A repeated create request with the same key returns the stored response, the same key with a different body returns 422, and a concurrent duplicate returns 409.

## Next pass

SPEC-006 adds the test suites, the delivery files and the compliance report. It states this pass as its prerequisite.
