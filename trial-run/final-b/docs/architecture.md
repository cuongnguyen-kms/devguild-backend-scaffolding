# Architecture

Acme.Orders is an order management API for small retail shops, used by shop staff. It is built as one solution with four layers (Clean Architecture, `A01`).

## Layers

```mermaid
graph TD
    Api --> Application
    Api --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Text fallback:

1. Api points to Application and Domain.
2. Infrastructure points to Application and Domain.
3. Application points to Domain.
4. Domain points to nothing.
5. Api references Infrastructure for the composition root only (`Program.cs` calls `AddInfrastructure`). No other Api file uses an Infrastructure type.

| Layer | Owns |
|---|---|
| Domain | Entities, business rules, domain errors. No package and no project reference. |
| Application | Use cases (services), repository and client interfaces, request and response contracts, validators, mappers. |
| Infrastructure | EF Core persistence, migrations, seeder, worker, typed HTTP client, secret store loading. |
| Api | Endpoints, pipeline, error handling, authentication wiring, logging, documentation. |

## Request flow

1. Api receives the request, checks the token and validates the body.
2. Api calls the Application service with a request contract.
3. The service calls Domain rules on the entity and calls a repository interface.
4. Infrastructure implements the repository and writes to PostgreSQL.
5. The service returns a response contract, never an entity.
6. Api writes the success envelope (`data` and `meta`) or a `ProblemDetails` error.

## Decision records

1. [adr-001-clean-architecture.md](decisions/adr-001-clean-architecture.md)
2. [adr-002-single-solution-layout.md](decisions/adr-002-single-solution-layout.md)
3. [adr-003-postgresql-with-ef-core.md](decisions/adr-003-postgresql-with-ef-core.md)
4. [adr-004-jwt-bearer-and-permission-policies.md](decisions/adr-004-jwt-bearer-and-permission-policies.md)
5. [adr-005-envelope-and-problem-details.md](decisions/adr-005-envelope-and-problem-details.md)
