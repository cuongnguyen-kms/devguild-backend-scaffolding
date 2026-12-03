# ADR-002: One solution layout with a solution root

## Status

Accepted

## Context

An agent must create the same folder tree on every run. The Demo uses one solution root with `src/` and `tests/` folders and one project per layer.

## Decision

1. Use one repository with one solution root.
2. Put one project per layer under `src/<Root>.<Layer>`.
3. Put test projects under `tests/<Root>.UnitTests` and `tests/<Root>.IntegrationTests`.
4. Take `<Root>` from choice P02 and `<Module>` from the first module of choice A02.
5. Keep the solution root file and build files in the stack folder, not in the neutral core.

## Consequences

Positive:

- The tree is predictable, so repeated runs give equivalent results.
- Project boundaries make the dependency rules checkable.

Negative:

- A small backend carries four projects.
- Other A01 options change the tree and need their own mapping.

## Alternatives Considered

### Alternative 1: One project with folders per layer

Description: Keep all layers in one project.

Pros:

- Fewer files to create.

Cons:

- The compiler cannot enforce the dependency directions.

### Alternative 2: One repository per layer

Description: Split each layer into its own repository.

Pros:

- Strong isolation.

Cons:

- Heavy to set up and to keep in sync for a new backend.
