# Architecture

Acme.Orders is an order management API for small retail shops, used by shop staff. It is built as four layers.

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
5. Api references Infrastructure only for the composition root (`Program.cs` calls `AddInfrastructure`).

| Layer | Owns |
|---|---|
| Domain | Entities, business rules, the domain exception |
| Application | Use cases (services), contracts, validators, mappers, interfaces for repositories and external services |
| Infrastructure | EF Core persistence, idempotency store, background worker, external client, secret store loading |
| Api | Endpoints, pipeline, error and success formats, authentication, logging, health, OpenAPI |

## Request flow

1. Api receives the request, applies the pipeline (correlation, error handling, headers, CORS, authentication, rate limit, authorization) and validates the request.
2. The endpoint calls the application service.
3. The service applies domain rules and calls a repository interface.
4. Infrastructure implements the repository and writes to PostgreSQL.
5. The service returns a response contract. Api wraps it in the success envelope.

## Decision records

1. [ADR-001: Clean Architecture](decisions/adr-001-clean-architecture.md)
2. [ADR-002: One solution with `src/` and `tests/`](decisions/adr-002-single-solution-layout.md)
3. [ADR-003: PostgreSQL with EF Core](decisions/adr-003-postgresql-with-ef-core.md)
4. [ADR-004: JWT bearer authentication and permission policies](decisions/adr-004-jwt-bearer-and-permission-policies.md)
5. [ADR-005: Success envelope and ProblemDetails errors](decisions/adr-005-envelope-and-problem-details.md)
