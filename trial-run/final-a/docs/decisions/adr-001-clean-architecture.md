# ADR-001: Clean Architecture

## Status

Accepted

## Context

The service is an order management API for small retail shops (P01). It needs a layout that keeps business rules apart from HTTP and database code. Choice A01 is "Clean Architecture".

## Decision

1. The solution has four layers: Domain, Application, Infrastructure and Api.
2. Api references Application and Domain, and Infrastructure only for the composition root (`Program.cs` calls `AddInfrastructure`). Infrastructure references Application and Domain. Application references Domain. Domain references nothing.
3. Files are grouped by module folder first (`Products`), then by kind.

## Consequences

Positive:

- Business rules are testable without a web host or a database.
- The dependency directions are stated and can be checked.

Negative:

- More projects and more mapping code than a single project.

## Alternatives Considered

### Alternative 1: Layered architecture

Description: The same four projects with folders by technical kind only.

Pros:

- Slightly fewer folders.

Cons:

- Features spread over many folders.

### Alternative 2: Vertical slice

Description: One folder per feature in Application and Api.

Pros:

- Everything for a feature sits together.

Cons:

- Different from the layout the checklist describes.
