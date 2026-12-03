# ADR-003: PostgreSQL with EF Core

## Status

Accepted

## Context

Choices D01 ("Provider-neutral (PostgreSQL by default)") and D02 ("ORM") apply. The data is relational: products, with a unique SKU.

## Decision

1. EF Core is the data-access library, with the Npgsql provider.
2. The provider is chosen by `Database:Provider` in configuration. Provider-specific code stays in the Infrastructure project.
3. Migrations are EF Core migrations, kept in `src/Acme.Orders.Infrastructure/Migrations/` and applied in a separate step. The application never applies them at startup.
4. Entities use UUID v7 IDs, audit columns, hard delete and an optimistic concurrency token (the PostgreSQL `xmin` column).

## Consequences

Positive:

- Constraints (unique SKU, maximum lengths) are enforced by the database and mapped to 409.
- Another provider needs a new case in one switch and a provider package.

Negative:

- Only PostgreSQL is wired today. The `xmin` token is PostgreSQL specific.

## Alternatives Considered

### Alternative 1: SQL-first data access

Description: Dapper with hand-written SQL.

Pros:

- Full control of queries.

Cons:

- More code for the common cases, and no migrations tool.

### Alternative 2: Document database

Description: MongoDB.

Pros:

- Flexible schema.

Cons:

- Orders and products fit a relational model with constraints.
