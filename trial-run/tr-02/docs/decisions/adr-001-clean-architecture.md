# ADR-001: Clean Architecture

Status: accepted

## Context

The service needs a structure that new features can copy, and dependency directions that a test can check (choice A01).

## Decision

Use four projects: Domain, Application, Infrastructure and Api. Dependencies point inward. Api composes the others in one place.

## Consequences

- Each feature touches four projects.
- The Domain project has no package reference.
- Replacing the database touches only Infrastructure.

## Alternatives considered

- Layered architecture by technical kind: simpler, but the framework default does not state dependency directions as strictly.
- Vertical slice: fewer files per feature, but harder for a small team to keep one pattern.
