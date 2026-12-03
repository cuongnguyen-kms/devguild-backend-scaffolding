# ADR-003: Dependency rules are enforced

## Status

Accepted

## Context

The layers only help if the dependency directions hold. Documents alone drift. The checklist (CB-02, CB-03, API-08, INT-08) and the architecture tests (TST-05, when `T04.ARCH = "Yes"`) express the rules as pass/fail items.

## Decision

1. Allow only these directions: Api to Application and Domain; Infrastructure to Application and Domain; Application to Domain; Domain to nothing.
2. Wire all implementations in one composition root in the Api project.
3. Return no entity from the API.
4. Use cloud SDKs only in Infrastructure.
5. Verify the rules with project references. When `T04.ARCH = "Yes"` (the default is "No"), also verify them with an architecture test.

## Consequences

Positive:

- A violation fails a check instead of surviving review.
- Domain stays free of framework and database references.

Negative:

- Mapping code is needed at each boundary.
- When `T04.ARCH = "Yes"`, an architecture test must be created and kept current.

## Alternatives Considered

### Alternative 1: Rules as guidance only

Description: Document the rules and rely on code review.

Pros:

- No extra tooling.

Cons:

- Violations pass unnoticed and accumulate.

### Alternative 2: Enforce by project references only

Description: Rely on the build to reject forbidden references.

Pros:

- No test code.

Cons:

- Does not catch rules inside a layer, such as an entity returned from an endpoint.
