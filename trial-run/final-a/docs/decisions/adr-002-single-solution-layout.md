# ADR-002: One solution with `src/` and `tests/`

## Status

Accepted

## Context

The service is one deployable unit. Several repositories would add overhead that a prototype does not need.

## Decision

1. One solution file, `Acme.Orders.slnx`, at the repository root.
2. Production projects live in `src/` and test projects in `tests/`.
3. Build properties (`Directory.Build.props`) and package versions (`Directory.Packages.props`) are defined once at the root.

## Consequences

Positive:

- One command builds and tests everything.
- One place for versions and analyzer settings.

Negative:

- All projects share one release cycle.

## Alternatives Considered

### Alternative 1: One repository per layer

Description: Publish each layer as its own package.

Pros:

- Independent versioning.

Cons:

- Too much overhead for one service.

### Alternative 2: Several solutions

Description: One solution for the service and one for the tests.

Pros:

- Smaller build for the service alone.

Cons:

- Two entry points for the same code.
