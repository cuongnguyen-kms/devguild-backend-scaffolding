# ADR-002: PostgreSQL through EF Core

Status: accepted

## Context

Choices D01 ("Provider-neutral (PostgreSQL by default)"), D02 ("ORM") and D03 ("ORM migrations").

## Decision

Use EF Core with the Npgsql provider. The `Database:Provider` setting chooses the provider in one switch inside `AddInfrastructure`. Migrations live in `src/Acme.Orders.Infrastructure/Migrations/` and are applied by a separate step.

## Consequences

- Provider code stays in Infrastructure.
- Another provider needs its package and one more `case` in the switch.
- The application never applies migrations at startup in Production.

## Alternatives considered

- SQL-first with Dapper: more control, but more code for the sample resource.
