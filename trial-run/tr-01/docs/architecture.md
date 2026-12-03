# Architecture

Acme.Orders is an order management API for small retail shops, used by shop staff. It is a prototype. It uses Clean Architecture with four layers in one solution.

## Layers

| Layer | Project | Owns |
|---|---|---|
| Domain | `Acme.Orders.Domain` | Entities (`BaseEntity`, `Product`), business rules, `DomainException` |
| Application | `Acme.Orders.Application` | Use cases (`ProductService`), contracts, repository and service interfaces, validators, mapper, application errors |
| Infrastructure | `Acme.Orders.Infrastructure` | EF Core `AppDbContext`, migrations, repositories, idempotency store, HTTP client, background worker, secret store provider |
| Api | `Acme.Orders.Api` | Endpoints, pipeline, validation filter, success envelope, ProblemDetails errors, authentication and authorization wiring, logging setup, composition root |

```mermaid
graph TD
    Api --> Application
    Api --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
    Api -. composition root only .-> Infrastructure
```

Text fallback:

1. Api points to Application and Domain.
2. Infrastructure points to Application and Domain.
3. Application points to Domain.
4. Domain points to nothing.
5. Api points to Infrastructure only in the composition root (`Program.cs`).

## Request flow

1. Api receives the request. The correlation middleware sets `X-Correlation-ID`.
2. `ValidationFilter<T>` validates the request with FluentValidation.
3. The endpoint calls the application service with the request.
4. The service runs the domain rules on the entity and calls the repository interface.
5. `ProductRepository` (Infrastructure) reads or writes PostgreSQL through EF Core.
6. The service returns a response contract, never the entity.
7. `SuccessEnvelopeFilter` wraps the body as `{ data, meta }`. Errors become ProblemDetails with `traceId` and `correlationId`.

## Key decisions

| Record | Decision |
|---|---|
| [adr-001](decisions/adr-001-clean-architecture.md) | Clean Architecture with four layers |
| [adr-002](decisions/adr-002-postgresql-ef-core.md) | PostgreSQL through EF Core, provider chosen by configuration |
| [adr-003](decisions/adr-003-pluggable-jwt.md) | Pluggable JWT bearer authentication with permission policies |
| [adr-004](decisions/adr-004-problem-details-and-envelope.md) | ProblemDetails errors and a `{ data, meta }` success envelope |
| [adr-005](decisions/adr-005-openapi-generation.md) | ASP.NET Core OpenAPI generation with Swagger UI |
