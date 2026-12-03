# RULE-007: Data Access

Checklist items: DAT-01, DAT-02, DAT-03, DAT-04, DAT-05, DAT-06
Conditions: per item, see the table

## Purpose

Define the shared data-access base, database configuration, migrations, entity conventions, constraints and development seed data.

## Conditions per item

| Item | Condition |
|---|---|
| DAT-01 | Always |
| DAT-02 | D01 = "Provider-neutral (PostgreSQL by default)" |
| DAT-03 | Always |
| DAT-04 | Always |
| DAT-05 | D01 is not "MongoDB" and not "DynamoDB" |
| DAT-06 | Always |

## Rules

1. RULE-007#1 A shared data-access base offers get by ID, paged list, add, update, delete and exists. (DAT-01)
2. RULE-007#2 A unit of work saves the changes. (DAT-01)
3. RULE-007#3 Every data-access method accepts a cancellation token. (DAT-01)
4. RULE-007#4 Feature-specific queries live in feature repositories, not in the base. (DAT-01)
5. RULE-007#5 The database provider is chosen by configuration (D01). (DAT-02)
6. RULE-007#6 Provider-specific code is isolated in the Infrastructure layer. (DAT-02)
7. RULE-007#7 Migrations (D03) are kept in source control. (DAT-03)
8. RULE-007#8 A separate step applies migrations. The application never applies them automatically at startup in Production. (DAT-03)
9. RULE-007#9 Each migration is backward compatible. (DAT-03)
10. RULE-007#10 A base entity carries the ID strategy (D04), the audit columns (D06), the delete strategy (D05) and the concurrency token (D07). (DAT-04)
11. RULE-007#11 Audit columns are filled automatically on insert and update. (DAT-04)
12. RULE-007#12 A stale update returns 409. (DAT-04)
13. RULE-007#13 Primary keys, foreign keys, unique indexes, NOT NULL and maximum lengths are defined in the mappings and present in the migrations. (DAT-05)
14. RULE-007#14 A duplicate value in a unique column returns 409 from the database constraint. (DAT-05)
15. RULE-007#15 A seeder fills development data. It runs only in Development and tests, and running it twice changes nothing. (DAT-06)

## How to verify

- DAT-01 (MUST): the sample CRUD uses the base operations, and unit tests replace the repository with a test double.
- DAT-02 (SHOULD): changing the provider in configuration needs no code change outside Infrastructure.
- DAT-03 (MUST): integration tests apply all migrations to an empty database.
- DAT-04 (MUST): a stale update returns 409, and audit fields are filled on insert and update.
- DAT-05 (MUST): a duplicate insert on a unique column returns 409 from the database constraint.
- DAT-06 (SHOULD): running the seeder twice changes nothing.

## Baseline profile

- D01 = "Provider-neutral (PostgreSQL by default)". Alternatives: PostgreSQL; SQL Server; MySQL / MariaDB; MongoDB; DynamoDB; Other. With any other option, DAT-02 does not apply. With MongoDB or DynamoDB, DAT-05 does not apply.
- D02 = "ORM". D03 = "ORM migrations". Alternatives: SQL-first, versioned SQL, document SDK.
- D04 = "UUID v7", D05 = "Hard delete", D06 = "CreatedAt/By + UpdatedAt/By", D07 = "Optimistic (row version / ETag)". Alternatives are listed in `choices.md`.
