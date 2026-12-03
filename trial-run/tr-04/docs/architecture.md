# Architecture

Acme.Orders uses Clean Architecture with four layers.

```mermaid
graph TD
    Api --> Application
    Api --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Text fallback: Api points to Application and Domain. Infrastructure points to Application and Domain. Application points to Domain. Domain points to nothing. Api references Infrastructure only in the composition root (`Program.cs`).

## Key decisions

- [ADR-001: Clean Architecture with four layers](decisions/adr-001-clean-architecture.md)
- [ADR-002: PostgreSQL through EF Core](decisions/adr-002-use-postgresql.md)
- [ADR-003: JWT bearer authentication with permission policies](decisions/adr-003-jwt-and-permission-policies.md)
- [ADR-004: Success envelope and ProblemDetails errors](decisions/adr-004-response-and-error-format.md)
