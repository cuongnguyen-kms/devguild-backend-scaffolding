# Architecture

Acme.Orders is a Clean Architecture ASP.NET Core Web API with four layers in one solution.

```mermaid
graph TD
    Api --> Application
    Api --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Text fallback:

1. Api points to Application and Domain. Api references Infrastructure in the composition root (`Program.cs`) only.
2. Infrastructure points to Application and Domain.
3. Application points to Domain.
4. Domain points to nothing.

## Request flow

1. Api receives the request, validates its shape and maps it to an Application request.
2. Application runs the use case and calls Domain rules on the entity.
3. Application calls a repository interface that it declares.
4. Infrastructure implements the repository and writes to PostgreSQL.
5. Application returns a response contract. No entity leaves the API.
6. Api wraps the response in the standard envelope (`data` and `meta`) or, on error, in a `ProblemDetails` body.

## Key decisions

- [ADR-001 Clean Architecture](decisions/adr-001-clean-architecture.md)
- [ADR-002 Single solution layout](decisions/adr-002-single-solution-layout.md)
- [ADR-003 PostgreSQL with EF Core](decisions/adr-003-postgresql-with-ef-core.md)
- [ADR-004 Pluggable JWT authentication](decisions/adr-004-pluggable-jwt-authentication.md)
- [ADR-005 Success envelope and ProblemDetails errors](decisions/adr-005-envelope-and-problem-details.md)
