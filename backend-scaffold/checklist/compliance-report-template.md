# Compliance Report Template

Copy this template to the project as `docs/compliance-report.md` after scaffolding and verification. Fill in one row for every applicable checklist item, and one row in the second table for every item that is not applicable from the start.

## Rules

1. Write one row per applicable item. An item is applicable when its trigger is satisfied by the effective answers (see `index.md`).
2. The row count equals the number of applicable items. Count the applicable items before and after you fill in the table.
3. Result is one of: `Done`, `Not done`, `Not applicable` with a reason.
4. Record a not-done item with a reason. Never omit it.
5. Write `Not applicable` in the main table only for an item whose trigger turned out unsatisfied after a choice changed. Give the reason in the row. Do not count it in `Applicable items`.
6. List every item whose trigger is not satisfied from the start in the second table, "Items not applicable from the start". Write the item ID and the choice answer that makes it not apply, for example `INT-02`, `B02 = "None"`. This table has one row per such item. Its rows are not counted in `Applicable items`.
7. When no CI system is available, write `local run: <command>` in Tests for an item whose check names CI (see `index.md`, "When a check cannot run as written").
8. In Files, list the paths of the files that satisfy the item, separated by `; `.
9. In Tests, list the tests or checks that verify the item, separated by `; `. Write `none` with a reason if no test applies.
10. Do not edit the header row.

## Report

Project: `<P02>`
Date: `<date>`
Applicable items: `<count>`

| ID | Result | Files | Tests |
|---|---|---|---|
| `<item ID>` | Done | `<path>` | `<test name or check>` |
| `<item ID>` | Not done: `<reason>` | `<path or none>` | `<none, with reason>` |
| `<item ID>` | Not applicable: `<reason>` | none | none |

### Items not applicable from the start

| ID | Choice answer that makes it not apply |
|---|---|
| `<item ID>` | `<choice ID> = "<answer>"` |

## Example (illustrative)

```markdown
| ID | Result | Files | Tests |
|---|---|---|---|
| CB-01 | Done | README.md | fresh clone builds |
| SEC-07 | Not done: audit trail deferred to the next pass | none | none, not built yet |
| TST-02 | Done | the pipeline file | local run: the test command with coverage |

Items not applicable from the start:

| ID | Choice answer that makes it not apply |
|---|---|
| INT-02 | B02 = "None" |
```
