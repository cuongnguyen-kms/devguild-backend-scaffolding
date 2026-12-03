# Backend Scaffolding Standard: Entry Guide

This document set tells a coding agent how to scaffold a consistent backend. Read this file first. Follow the steps in order.

## Reading order

1. This file.
2. `standard/choices.md`: the choices a team makes. Its "Count" section gives the number of rows and of answers.
3. `standard/defaults-profile.md`: the baseline answer for each choice.
4. `architecture/architecture.md`: layers, dependency directions and key decisions.
5. `standard/rules/`: the rules every pass must follow.
6. `standard/specs/`: the build passes, in numeric order.
7. The stack folder for the chosen language (for the baseline: `standard/stack-dotnet/`). Read its `profile.md` first. Read it only after every choice is recorded in `docs/choices.md` (Workflow step 1), because the language is a choice.
8. `checklist/index.md`, then the area files in `checklist/`.

The core documents are language-neutral. Only a stack folder names language-specific tools and commands. Examples in other documents are labelled as examples.

## Workflow

1. Collect choices.
   1. Open `standard/choices.md`.
   2. Use the default from `standard/defaults-profile.md` when the user gives no answer.
   3. For a choice with no default (P01, P02, P03, A02, SEC02), stop and ask the user.
   4. Record the effective answer for every choice in `docs/choices.md` in the new project. Use one table with the columns ID, Answer and Source (`user` or `default`). Create this file before the first spec runs. Read every later answer from it.
2. Scaffold.
   1. Run the specs in `standard/specs/` in numeric order.
   2. For each spec, also read the spec of the same number in the stack folder, and follow the file map of the stack folder for every path and file name.
   3. Create only what does not exist.
   4. If a prerequisite pass is missing, stop and name the missing pass. A pass is missing when its items were not built. A pass is not missing when one of its Done-when items is recorded Not done (see step 2.5).
   5. If a Done-when item needs a service that is not available (for example a container runtime, a database or a cloud account), do not stop. Build everything that can be built. Record the item as Not done with the reason, and go on to the next spec. A later item that depends on it is also recorded Not done with the reason. A missing CI system is not such a case: record a check that names CI (CB-06, SEC-08 and others) by item 1 of `checklist/index.md`, "When a check cannot run as written".
3. Verify.
   1. Open `checklist/index.md`.
   2. Decide which items apply from the effective answers.
   3. Check each applicable item with its "How to verify" step in the area file. When no CI system is available, follow item 1 of `checklist/index.md`, "When a check cannot run as written".
4. Write the compliance report.
   1. Copy `checklist/compliance-report-template.md`.
   2. Write one row per applicable item. The row count equals the count of items whose trigger is satisfied.
   3. Record a not-done item with a reason. Never omit it.
   4. List each item that is not applicable from the start in the "Items not applicable from the start" table of the template.

## ID scheme

| Kind | Format | Example | Where it is defined |
|---|---|---|---|
| Choice | letters and digits, optional `.SUB` | `A01`, `API07.PAG` | `standard/choices.md` |
| Checklist item | area prefix, hyphen, number | `CB-01` | `checklist/` |
| Rule | `RULE-nnn`, file `rule-nnn-<topic>.md` | `RULE-001` | `standard/rules/` |
| Spec | `SPEC-nnn`, file `spec-nnn-<topic>.md` | `SPEC-001` | `standard/specs/` |

Cite a choice in any document as `<ID> = "<option>"`, for example `A01 = "Clean Architecture"`.

## Path map

| Path | Content |
|---|---|
| `AGENTS.md` | This entry guide. |
| `standard/` | The standard: `choices.md`, `defaults-profile.md`, `rules/`, `specs/`, and one stack folder per language. |
| `checklist/` | `index.md`, `compliance-report-template.md` and the area files `01` to `09`. |
| `architecture/` | `architecture.md` and `decisions/`. |
| `adapters/` | Optional adapter files for specific agent tools may exist here. They add convenience only. This guide works without them. |

## Rules for the agent

1. Never guess a choice that has no default. Ask the user.
2. Never skip an applicable checklist item. Report it as done or not done.
3. Follow the dependency directions in `architecture/architecture.md`.
4. Keep secrets out of source code, configuration files and images.
5. Run the same steps on every run so that repeated runs give structurally equivalent results.
