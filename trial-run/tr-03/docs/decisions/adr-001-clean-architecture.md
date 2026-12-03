# ADR-001: Clean Architecture

## Context

The service needs a structure in which business rules do not depend on frameworks or the database (choice A01).

## Decision

Use four layers: Domain, Application, Infrastructure and Api, with the dependency directions in `docs/architecture.md`.

## Consequences

Domain stays free of package references. Infrastructure is replaceable behind Application interfaces. More projects and mapping code than a layered single project.
