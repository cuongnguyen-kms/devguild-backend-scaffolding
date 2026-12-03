# ADR-003: PostgreSQL with EF Core

## Context

Choices D01 (provider-neutral, PostgreSQL by default), D02 (ORM), D03 (ORM migrations).

## Decision

Use EF Core with the Npgsql provider. The provider is chosen by the `Database:Provider` setting inside Infrastructure only. Migrations are kept in source control and applied by a separate step, never at startup.

## Consequences

Provider-specific code stays in Infrastructure. Concurrency uses the PostgreSQL `xmin` row version.
