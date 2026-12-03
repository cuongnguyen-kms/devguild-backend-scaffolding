# SPEC-004: Data Access

ID: SPEC-004
Pass: fourth build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).
Rules applied: RULE-007

## Purpose

Add the persistence layer: the database connection, the shared data-access base, the base entity, migrations, constraints and development seed data. No feature entity exists yet.

## Prerequisites

1. SPEC-003 is done: its Done-when list passes.
2. These choices have effective answers: `D01` to `D07`, `DEV01`, `T03`.

If a prerequisite is missing, stop and name the missing pass or choice in your message to the user. Do not guess a value.

## Rule: create only what does not exist

Create each item only if it does not already exist. If an item exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

1. Database configuration: the provider is chosen by configuration (`D01`), and the connection settings are a typed, validated settings section. Provider-specific code stays in the Infrastructure layer. (RULE-007#5, RULE-007#6)
2. The local database service in the local environment from `DEV01`, with its connection settings in the example secrets file.
3. A readiness check for the database, added to the readiness endpoint from SPEC-003.
4. A base entity with the ID strategy (`D04`), the audit columns (`D06`), the delete strategy (`D05`) and the concurrency token (`D07`). Audit columns are filled automatically on insert and update. (RULE-007#10, RULE-007#11)
5. A shared data-access base (the access approach is `D02`) with these operations: get by ID, paged list, add, update, delete and exists. The paged list of the base takes no filter. A list endpoint that filters by owner or by field uses a search operation on the feature repository (SPEC-005 item 2): it filters by owner and by allow-listed fields, sorts by an allow-listed field with the ID as tie-break, and returns one page and the total count. Every method accepts a cancellation token. Feature-specific queries do not go in the base. (RULE-007#1, RULE-007#3, RULE-007#4)
6. A unit of work that saves the changes. (RULE-007#2)
7. The mapping of a stale update to a 409 conflict, through the error handler from SPEC-003. (RULE-007#12)
8. The mapping of a unique-constraint violation to a 409 conflict. (RULE-007#14)
9. Migrations (`D03`) in source control (create them after the last code pass, see the pass order in SPEC-003), an empty initial migration, and a separate step that applies them. The application never applies migrations at startup in Production. Each migration is backward compatible. (RULE-007#7 to RULE-007#9)
10. A seeder for development data. It runs only in Development and tests, and running it twice changes nothing. Seeded rows that belong to an owner use a fixed seed owner ID that the development token can use, so the list endpoint shows them to that user. (RULE-007#15)
11. The constraint conventions for later entities: primary keys, foreign keys, unique indexes, NOT NULL and maximum lengths are defined in the mappings and present in the migrations. Skip this item when `D01` is "MongoDB" or "DynamoDB". (RULE-007#13)
12. Conditional: the audit store when `SEC04` = "Yes" (append-only, written in the same transaction as the change). The tenant filter on every query when `I04` is not "No".

## Leaves behind

1. A database that starts locally and is reached through one data-access base.
2. A base entity that later entities inherit.
3. A migration step and a seeder that later passes extend.
4. Conflict handling that later endpoints reuse.

## Done when

Each line is a pass/fail statement. See `../../checklist/index.md` for the item list and the area files in `../../checklist/` for the item text.

1. DAT-01: the data-access base offers get by ID, paged list, add, update, delete and exists, with a cancellation token on every method, and a unit test replaces the repository with a test double.
2. DAT-02: changing the provider in configuration needs no code change outside Infrastructure. This applies when `D01` is "Provider-neutral (PostgreSQL by default)".
3. DAT-03: a test applies all migrations to an empty database.
4. DAT-04: a stale update returns 409, and audit fields are filled on insert and update. The sample resource in SPEC-005 exercises this check.
5. DAT-05: a duplicate insert on a unique column returns 409 from the database constraint. This applies when `D01` is not "MongoDB" and not "DynamoDB". The sample resource in SPEC-005 exercises this check.
6. DAT-06: running the seeder twice changes nothing.

## Next pass

SPEC-005 builds the sample resource on this pass. It states this pass as its prerequisite.
