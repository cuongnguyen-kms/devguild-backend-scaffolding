# Architecture

Acme.Orders is an order management API for small retail shops, used by shop staff. It is a prototype. The `products` resource is the sample that every later feature copies.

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
5. Api references Infrastructure only for the composition root (`Program.cs` calls `AddInfrastructure`). No other Api file uses an Infrastructure type.

| Layer | Owns |
|---|---|
| Domain | Entities, the base entity, domain errors |
| Application | Use cases, requests and responses, validators, mapping, interfaces for repositories and external services |
| Infrastructure | EF Core persistence, migrations, the idempotency store, the sample worker and the sample HTTP client, the secret store adapter |
| Api | Endpoints, the request pipeline, the response and error format, authentication, logging, health, OpenAPI |

## Request flow

1. The pipeline adds the correlation ID, handles errors, applies security headers, rate limits, CORS, authentication and authorization.
2. A validation filter checks the request type.
3. The endpoint calls the application service.
4. The service calls a repository interface. Infrastructure implements it with EF Core.
5. The service returns a response contract. The success filter wraps it in `{ "data": ..., "meta": ... }`.

## Key decisions

| Record | Decision |
|---|---|
| [adr-001](decisions/adr-001-clean-architecture.md) | Clean Architecture with four layers |
| [adr-002](decisions/adr-002-postgresql-with-ef-core.md) | PostgreSQL through EF Core, provider chosen by configuration |
| [adr-003](decisions/adr-003-envelope-and-problem-details.md) | Standard success envelope and ProblemDetails errors |
| [adr-004](decisions/adr-004-jwt-authentication-with-dev-token.md) | JWT bearer authentication, with a development token for local use |
| [adr-005](decisions/adr-005-optimistic-concurrency-and-ownership.md) | Optimistic concurrency with the row version, and ownership by creator |
| [adr-006](decisions/adr-006-idempotency-in-the-database.md) | Idempotency records stored in the database |
