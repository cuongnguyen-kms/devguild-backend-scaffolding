# ADR-002: Single solution layout

## Context

The team is small and the system is a prototype (P03, P04).

## Decision

One solution file, `src/` for the four layer projects and `tests/` for unit and integration tests. Central package management and a lock file per project.

## Consequences

One build and one test command. Splitting into services later needs a new decision.
