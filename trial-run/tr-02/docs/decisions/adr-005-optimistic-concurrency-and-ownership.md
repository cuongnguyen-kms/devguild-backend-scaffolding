# ADR-005: Optimistic concurrency and ownership

Status: accepted

## Context

Choice D07 ("Optimistic (row version / ETag)"). The sample resource must return 404 for another user's data (SEC-02).

## Decision

The base entity carries `Version`, mapped to the PostgreSQL `xmin` column. The API sends it as `ETag`. An update reads `If-Match`: a mismatch returns 412, and a conflicting save returns 409. The owner of a sample row is the user in `CreatedBy`. The service returns 404 when the caller is not the owner.

## Consequences

- Rows created by the seeder belong to the user `system`, so no caller sees them in lists.
- Moving to tenant ownership later replaces the `CreatedBy` check.

## Alternatives considered

- A separate owner column: clearer, but adds a column that the audit columns already cover.
