# ADR-004: The spreadsheet is the choice menu and the Demo is the structure reference

## Status

Accepted

## Context

Two sources exist. The spreadsheet lists every choice, its options and its default. The Demo shows a working structure and style, but makes some choices differently, for example no ORM, authentication deferred and its own response envelopes.

## Decision

1. Use the spreadsheet as the menu of choices and options.
2. Use the Demo only as the reference for structure and style.
3. Use the baseline in `defaults-profile.md` when the user gives no answer.
4. Record each known difference in "Baseline versus alternative" in `architecture.md`. Keep each alternative selectable.

## Consequences

Positive:

- Every choice has one baseline and one stated alternative.
- No Demo-specific decision is hidden.

Negative:

- The differences list must be kept current when either source changes.

## Alternatives Considered

### Alternative 1: Copy the Demo choices as the baseline

Description: Make the Demo's choices the defaults.

Pros:

- The baseline matches a working example.

Cons:

- Removes options the spreadsheet offers.
- Defers authentication in the default result.

### Alternative 2: Use the spreadsheet only

Description: Ignore the Demo.

Pros:

- One source.

Cons:

- Loses the structure and style the team already validated.
