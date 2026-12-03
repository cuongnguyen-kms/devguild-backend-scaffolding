# ADR-001: Clean Architecture as the baseline

## Status

Accepted

## Context

The source spreadsheet names "Layered architecture" as the default for choice A01. The Demo uses Clean Architecture. Agents need one layout to follow, and the checklist and architecture tests verify the Clean Architecture dependency directions.

## Decision

1. The baseline for A01 is "Clean Architecture".
2. `backend-scaffold/standard/defaults-profile.md` sets A01 to Clean Architecture and labels it as the one departure from the spreadsheet.
3. `architecture.md` maps the other four options onto the same layers and states what changes in the folder tree.

## Consequences

Positive:

- One layout for agents to follow by default.
- The dependency directions match the checklist and the architecture tests.

Negative:

- The baseline differs from the spreadsheet default, so the defaults profile must always say so.
- Other options need a mapping to stay consistent.

## Alternatives Considered

### Alternative 1: Keep Layered architecture as the baseline

Description: Use the spreadsheet default.

Pros:

- No departure from the spreadsheet.

Cons:

- Departs from the Demo.
- Leaves two layouts in use.

### Alternative 2: Treat all A01 options equally

Description: Give no baseline and document each option separately.

Pros:

- No option is favored.

Cons:

- No single layout, so results vary between agent runs.
