# ADR-002: One solution with `src/` and `tests/`

## Status

Accepted.

## Context

The product is one deployable service. The team wants one command to build and one command to test.

## Decision

Keep one solution file (`Acme.Orders.slnx`) at the repository root. Put the four layer projects in `src/` and the two test projects in `tests/`. Share build properties, package versions and formatting rules from the repository root.

## Consequences

1. `dotnet build` and `dotnet test` work from the root with no arguments.
2. Package versions are declared once (`Directory.Packages.props`) and locked per project.
3. Splitting into several services later means splitting the solution.

## Alternatives rejected

1. One solution per layer: no benefit for a single service.
2. Projects in the repository root: mixes source and tests.
