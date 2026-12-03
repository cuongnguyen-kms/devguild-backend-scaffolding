# ADR-002: PostgreSQL through EF Core

## Context

D01 is provider-neutral with PostgreSQL by default. D02 is an ORM and D03 is ORM migrations.

## Decision

Use EF Core with the Npgsql provider. `Database:Provider` selects the provider in one switch inside `AddInfrastructure`. Migrations live in `src/Acme.Orders.Infrastructure/Migrations/` and are applied as a separate step (`dotnet ef database update` or `migrations.sql`).

## Consequences

- A different provider needs a new case in the switch and a provider package, both inside Infrastructure.
- The row version maps to the PostgreSQL `xmin` column. Another provider needs a `byte[]` token.

## Alternatives rejected

- SQL-first (Dapper): more control, but no generated migrations.
- Applying migrations at startup: simple, but unsafe for Production rollouts.
