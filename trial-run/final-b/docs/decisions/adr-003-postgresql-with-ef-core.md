# ADR-003: PostgreSQL with EF Core

## Status

Accepted.

## Context

Choices `D01 = "Provider-neutral (PostgreSQL by default)"` and `D02 = "ORM (EF Core / JPA / Prisma / SQLAlchemy)"`. The team wants migrations in source control and a database provider chosen by configuration.

## Decision

Use EF Core with the Npgsql provider. The provider is chosen by the `Database:Provider` setting in one switch inside `AddInfrastructure`. Migrations are EF Core migrations kept in `src/Acme.Orders.Infrastructure/Migrations/` and applied by a separate step, never at startup in Production. The concurrency token is the PostgreSQL system column `xmin`.

## Consequences

1. Another relational provider needs one more `case` and its package, in Infrastructure only.
2. A stale update becomes a 409 and a unique violation becomes a 409.
3. Integration tests need a PostgreSQL container (Testcontainers), so they need Docker.

## Alternatives rejected

1. SQL-first access (Dapper): more hand-written SQL for the same sample resource.
2. A document database: the order data is relational.
