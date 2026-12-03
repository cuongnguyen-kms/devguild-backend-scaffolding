# Backend Scaffolding Standard: User Guide

This folder is a set of markdown documents that tell a coding agent how to scaffold a backend and check it. You give the agent the documents and answer a few questions. The agent builds the project and writes a compliance report.

The agent's own instructions are in `AGENTS.md`. This README is for you, the person who runs the process.

## What you get

1. A backend project scaffolded to the standard, in the language and architecture you choose.
2. `docs/choices.md` in that project, recording every choice and whether it came from you or from a default.
3. A compliance report that lists every checklist item as done or not done, with a reason for each item not done.

## Before you start

1. Pick a coding agent that can read files and write to a project folder.
2. Create or open the empty project folder where the backend will go.
3. Make the `backend-scaffold/` folder available to the agent. Copy it into the project, or give the agent its path.
4. Prepare answers to the five questions that have no default:

| ID | Question |
|---|---|
| P01 | Describe the product, domain and main users. |
| P02 | Solution or root package name, for example `Acme.Orders`. |
| P03 | Project stage: prototype, MVP, production launch, mature production system, or migration. |
| A02 | Modules or main resources to scaffold, comma separated. The first one gets the sample CRUD. |
| SEC02 | Data sensitivity: public, internal, personal data, financial or regulated, or need assessment. |

## How to run it

1. Tell the agent to read `backend-scaffold/AGENTS.md` and follow its workflow.
2. The agent asks for the five answers above. It never guesses them.
3. For every other choice, the agent uses the default in `standard/defaults-profile.md`. To change a default, tell the agent your answer before it starts, or edit `docs/choices.md` before the first spec runs.
4. The agent scaffolds the project by running the specs in `standard/specs/` in numeric order, with the matching spec in the stack folder.
5. The agent checks each applicable item in `checklist/` and writes the compliance report from `checklist/compliance-report-template.md`.

Claude Code users can run `/setup-backend` after installing the adapter. See `adapters/claude-code/README.md`. Other agents need no adapter.

Example prompt for any agent:

```text
Read backend-scaffold/AGENTS.md and follow its workflow to scaffold a backend in this folder.
```

## What to review afterwards

1. Open `docs/choices.md`. Confirm each answer is what you meant.
2. Open the compliance report. Read every row marked Not done and its reason. Typical reasons are a missing container runtime, database or CI system.
3. Build and run the project with the commands the stack folder gives.

## Folder map

| Path | Purpose |
|---|---|
| `AGENTS.md` | Entry guide for the agent. It defines the workflow and the reading order. |
| `standard/choices.md` | Every choice, its options and its default. |
| `standard/defaults-profile.md` | The baseline answer for each choice. |
| `standard/rules/` | Rules every pass must follow (`RULE-001` to `RULE-012`). |
| `standard/specs/` | Language-neutral build passes (`SPEC-001` to `SPEC-006`). |
| `standard/stack-dotnet/` | The C# / .NET stack: profile, file map and one spec per pass. |
| `checklist/` | The verification checklist, nine area files, and the report template. |
| `architecture/` | Architecture overview and decision records (`decisions/`). |
| `adapters/` | Optional per-tool helpers. Currently `claude-code/`. |

## Supported stacks

Only `standard/stack-dotnet/` exists today. The baseline answer for the language choice (L01) is C# / .NET. If you choose another language, the agent has no stack folder for it. Add one first, or expect the agent to stop and ask.

## Tips

1. Run the same steps each time. The documents are written so that repeated runs give structurally equivalent results.
2. Never put real secrets in any file. Examples use placeholders such as `<change-me>`.
3. If a run stops on a missing prerequisite pass, the message names the pass. Run that pass first, then continue.
4. If an agent gives different results on the same input, report the step that was unclear so the document can be fixed.
