# ADR-002: PostgreSQL through EF Core

## Context

The service needs a relational store with optimistic concurrency and unique constraints.

## Decision

Use PostgreSQL through EF Core and Npgsql (D01 = "Provider-neutral (PostgreSQL by default)", D02 = ORM). The provider is chosen by configuration and its code stays in Infrastructure. The row version uses the PostgreSQL `xmin` column.

## Consequences

Migrations are EF Core migrations, applied by a separate step. Another provider needs a new provider package and a case in `AddInfrastructure`.
