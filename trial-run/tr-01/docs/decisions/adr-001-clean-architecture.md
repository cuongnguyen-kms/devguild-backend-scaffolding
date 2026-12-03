# ADR-001: Clean Architecture with four layers

## Context

The team scaffolds a backend that later features copy. Layers must stay testable and free of framework code in the domain.

## Decision

Use Clean Architecture (A01) with the projects Domain, Application, Infrastructure and Api in one solution. Api holds the only composition root.

## Consequences

- Domain has no package or project reference.
- Infrastructure is reached only through interfaces declared in Application.
- Each new module repeats the same folders in each project.

## Alternatives rejected

- Layered architecture: groups by technical kind only, so module code is spread out.
- Vertical slice: fewer shared abstractions, but the standard verifies Clean Architecture dependency directions.
