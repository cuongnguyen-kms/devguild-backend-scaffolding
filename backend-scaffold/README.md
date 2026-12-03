# Backend Scaffolding Standard: User Guide

This folder is a set of markdown documents that tell a coding agent how to scaffold a backend and check it. You give the agent the documents and answer a few questions. The agent builds the project, verifies it, and writes a compliance report.

The agent's own instructions are in `AGENTS.md`. This README is for you, the person who runs the process.

## Contents

1. [What the standard gives you](#what-the-standard-gives-you)
2. [How the documents fit together](#how-the-documents-fit-together)
3. [Before you start](#before-you-start)
4. [Step by step: scaffold a new backend](#step-by-step-scaffold-a-new-backend)
5. [Choices in detail](#choices-in-detail)
6. [What the agent builds](#what-the-agent-builds)
7. [How verification and the report work](#how-verification-and-the-report-work)
8. [After the scaffold: add a feature](#after-the-scaffold-add-a-feature)
9. [Using Claude Code](#using-claude-code)
10. [Using another agent](#using-another-agent)
11. [Folder map](#folder-map)
12. [Supported stacks](#supported-stacks)
13. [Troubleshooting](#troubleshooting)
14. [Glossary](#glossary)

## What the standard gives you

When a run finishes, the target project holds:

1. A backend project scaffolded to the standard, in the layout and with the libraries that your choices select.
2. `docs/choices.md`: every choice with its answer and its source (`user` or `default`).
3. One complete sample resource, built through every layer. It is the pattern for all later features.
4. Unit and integration tests, delivery files (Dockerfile, Docker Compose, CI pipeline file) and a project `README.md`.
5. `docs/compliance-report.md`: one row for every checklist item that applies, marked Done or Not done with the files and tests that prove it.

The documents are language-neutral. Only a stack folder names language-specific libraries and commands. Today the only stack folder is `standard/stack-dotnet/`.

## How the documents fit together

Think of the set as five layers. Each one answers a different question.

| Layer | Folder | Question it answers |
|---|---|---|
| Choices | `standard/choices.md`, `standard/defaults-profile.md` | What does this team decide, and what is the default? |
| Architecture | `architecture/` | How are the layers arranged, and which layer may use which? |
| Rules | `standard/rules/` | What must always be true? Each rule is a list of pass/fail statements. |
| Specs | `standard/specs/` | In what order does the agent build the project? Each spec is one build pass. |
| Checklist | `checklist/` | How do we prove the result is right? |

The flow in one line: choices decide which checklist items apply, the specs build the project, the rules say how, and the checklist and report prove it.

The documents link to each other with IDs:

| Kind | Format | Example |
|---|---|---|
| Choice | letters and digits | `A01`, `API07.PAG` |
| Rule | `RULE-nnn`, with `RULE-nnn#n` for one statement | `RULE-003#14` |
| Spec | `SPEC-nnn` | `SPEC-005` |
| Checklist item | area prefix, hyphen, number | `CB-01`, `API-09` |

## Before you start

1. **Pick a coding agent** that can read files, write to a folder and run commands. Claude Code has an optional adapter. Others work with the entry guide alone.
2. **Open an empty project folder** where the backend will go. Open it as the agent's working folder.
3. **Make `backend-scaffold/` available** to the agent. Copy it into the project, or give the agent its path. The documents refer to paths such as `backend-scaffold/standard/choices.md`.
4. **Install the tools the stack needs.** For the .NET baseline: the .NET SDK, Git, and Docker. Docker is needed for the local database and for integration tests that use a PostgreSQL container. Without Docker the agent still builds the project, but it records every check that needs a container as Not done.
5. **Prepare answers to the five questions that have no default.** The agent stops and asks for them:

| ID | Question | Example |
|---|---|---|
| `P01` | Describe the product, domain and main users. | Order management API for small retail shops |
| `P02` | Solution or root package name. | `Acme.Orders` |
| `P03` | Project stage: prototype, MVP, production launch, mature production system, or migration. | Prototype / proof of concept |
| `A02` | Modules or main resources to scaffold, comma separated. The first one gets the sample CRUD. | `products` |
| `SEC02` | Data sensitivity: public, internal, personal data, financial or regulated, or need assessment. | Internal |

## Step by step: scaffold a new backend

1. **Start the agent** in the project folder and tell it to read `backend-scaffold/AGENTS.md` and follow its workflow.

   ```text
   Read backend-scaffold/AGENTS.md and follow its workflow to scaffold a backend in this folder.
   ```

2. **Answer the questions.** The agent asks for `P01`, `P02`, `P03`, `A02` and `SEC02`. To change any default, say so now (see [Choices in detail](#choices-in-detail)).
3. **Check `docs/choices.md`.** The agent writes it before the first spec runs. It holds one row per choice with an answer: ID, Answer and Source. Fix any wrong answer before the agent goes on. The specs read every answer from this file.
4. **Let the agent run the build passes** in order. Each pass starts only when the pass before it is done.

   | Pass | Topic | What it adds |
   |---|---|---|
   | `SPEC-001` | Repository and solution | The repository and project structure. The code base builds and runs with one command and holds no features yet |
   | `SPEC-002` | Service | A service that starts, takes configuration, and answers a first liveness request |
   | `SPEC-003` | Cross-cutting concerns | What every endpoint shares: request pipeline, response and error format, validation, security, API versioning and documentation, logging, correlation, health, tracing and shutdown |
   | `SPEC-004` | Data access | Database connection, shared data-access base, base entity, migrations, constraints and development seed data |
   | `SPEC-005` | Sample resource | One complete resource with five operations, through every layer, with tests |
   | `SPEC-006` | Verification and report | Complete test suites, coverage report, delivery files and documentation, then verification and the compliance report |

   The integration items (background worker, external system client, cloud integrations) have no spec of their own. The agent builds them after SPEC-005 and before the report. See `standard/specs/index.md`.
5. **Read the final message and the report.** Read every row marked Not done and its reason.
6. **Run the project** with the steps in its own `README.md`. For .NET these are tool restore, restore, start the database with Docker Compose, set the connection string as a user secret, apply migrations, and run the API.

The agent follows these rules on every run:

1. It never guesses a choice that has no default. It asks you.
2. It creates only what does not exist, and never overwrites your files.
3. If a build pass is missing, it stops and names the pass.
4. If a step needs a service that is not available (Docker, a database, a cloud account), it does not stop. It builds everything else, records the item as Not done with the reason, and goes on.
5. It never puts a real secret in a file. Examples use placeholders such as `<change-me>`.

## Choices in detail

`standard/choices.md` lists 66 rows. Two are group rows (`API07`, `T04`) with no answer of their own, so `docs/choices.md` holds 64 answers. Five have no default, so you answer them.

| Category | Rows | What it covers |
|---|---|---|
| Project | 4 | Product, name, stage, scale |
| Language and runtime | 4 | Language, runtime version, web framework, compiler strictness |
| Architecture | 3 | Architecture style, modules, object mapping |
| API | 15 | Style, versioning, response and error formats, documentation, validation, pagination, filtering, idempotency, rate limiting, CORS |
| Data | 7 | Database, data access, migrations, ID strategy, delete strategy, audit columns, concurrency control |
| Identity and access | 4 | Authentication, authorization model, service-to-service authentication, multi-tenancy |
| Background work and integrations | 8 | Worker, queue, external system integration, caching, object storage, notifications, real-time, cloud integrations |
| Observability | 4 | Logging, tracing and metrics, correlation ID header, health checks |
| Testing and quality | 11 | Test frameworks and types, coverage, formatter, static analysis |
| Development and delivery | 3 | Local environment, local secrets, container image |
| Security | 3 | Data sensitivity, secret store when deployed, audit trail of user actions |

How to change a choice:

1. Tell the agent your answer before it starts. It records it in `docs/choices.md` with Source `user`.
2. Or edit `docs/choices.md` after the agent creates it and before the first spec runs.
3. Use only an option listed for that choice in `standard/choices.md`, or free text where the choice allows it.
4. If you answer "Other" or "Recommend for me", the agent asks you for the detail before it scaffolds.
5. If you choose a library other than the stack default, the agent asks you for the replacement first.

A choice changes more than code. It also decides which checklist items apply. For example, `API07.RATE = "No"` removes the rate-limiting item `API-11` from the report.

Change choices before scaffolding. Changing one afterwards means re-running the affected passes, and the agent will not overwrite files that already exist.

## What the agent builds

The default architecture is Clean Architecture with four layers in one solution. The decision is in `architecture/decisions/adr-001-clean-architecture-baseline.md`.

| Layer | Owns |
|---|---|
| Domain | Entities, business rules, domain errors. References nothing. |
| Application | Use cases, interfaces for repositories and external services, request and response contracts. References Domain. |
| Infrastructure | Database access, external clients, secret store adapters. References Application and Domain. |
| Api | Endpoints, validation, error formatting, authentication wiring. References Application and Domain. |

The dependency directions are enforced by a test, not only by documentation (`architecture/decisions/adr-003-enforced-dependency-rules.md`). No entity is returned from the API: every result is mapped to a response type.

The architecture folder also holds five decision records (ADR-001 to ADR-005). Read them when you want to know why a rule exists.

The stack folder's `file-map.md` lists every file of the baseline project with its exact path. The agent creates no file the map does not list, except build output.

## How verification and the report work

The checklist has 65 items in nine areas. Each item has a level (MUST or SHOULD), a trigger, a requirement, an example, and a "How to verify" step.

| Area | Prefix | Items |
|---|---|---|
| Codebase setup | `CB` | 8 |
| API | `API` | 16 |
| Security and identity | `SEC` | 8 |
| Data and persistence | `DAT` | 6 |
| Background work and integrations | `INT` | 8 |
| Observability | `OBS` | 6 |
| Testing and quality | `TST` | 6 |
| Build and delivery | `DEL` | 3 |
| Production readiness | `OPS` | 4 |

How the agent decides what applies:

1. An item with the trigger `Always` applies to every project.
2. Other items apply only when your effective answers satisfy the trigger, for example `API07.IDEM = "Yes"`.
3. Items that do not apply are listed in the report's table "Items not applicable from the start", with the choice answer that excludes them.

How to read the report (`docs/compliance-report.md` in the new project):

1. The header states the project, the date and the number of applicable items. The row count must equal that number.
2. Each row has an item ID, a result, the files that satisfy it, and the tests or checks that prove it.
3. Done means the check ran and passed.
4. Not done always has a reason. Typical reasons:
   1. No container runtime. Checks that need PostgreSQL or a container cannot run.
   2. No CI system. A check that names CI is Done when the pipeline file holds the step and the same command passes in a local run. The report writes `local run: <command>`.
   3. A secret scanner is not installed.
5. A test over a stub does not count as proof for an item that needs stored data. Those items stay Not done until a test runs against a real database.

Fix a Not done item by providing the missing service, then asking the agent to re-run the check for that item.

## After the scaffold: add a feature

The sample resource built in SPEC-005 is the pattern for every later resource. The project `README.md` has a section "Reference pattern" that names it.

To add another resource or endpoint:

1. Tell the agent to add it, using the sample resource as the pattern. With Claude Code, use the `add-feature` skill (see below).
2. Give it the module name (singular and plural), its fields with type, length and required flag, and the unique field.
3. Confirm the field list the agent proposes before it writes files.
4. Review what it created: entity, repository interface and class, migration, request and response types, validators, mapping, service, endpoints, permissions, seed rows, and unit and integration tests.
5. Run the new migration, then the tests.

The agent creates only what is missing, adds a new migration, and does not change earlier migrations, other resources or your choices.

## Using Claude Code

The adapter in `adapters/claude-code/` adds one command and three skills. It holds no rules. Every rule stays in the neutral documents.

| File | Role |
|---|---|
| `.claude/commands/setup-backend.md` | Starts a run: read `backend-scaffold/AGENTS.md` and follow its workflow. |
| `.claude/skills/scaffold-backend/SKILL.md` | Runs the build passes in order. |
| `.claude/skills/verify-backend/SKILL.md` | Verifies the project and writes the compliance report. |
| `.claude/skills/add-feature/SKILL.md` | Adds one more resource to a scaffolded backend. |

Install and run:

1. Copy the `.claude/` folder from `adapters/claude-code/` into the root of the project.
2. Make sure `backend-scaffold/AGENTS.md` exists in the project.
3. Start Claude Code in the project and run:

   ```text
   /setup-backend
   ```

4. After the scaffold, ask for new work in plain words, for example "add an endpoint for orders". Claude Code uses `add-feature`.

## Using another agent

No adapter is needed. Any coding agent can read `backend-scaffold/AGENTS.md` and follow its workflow. The entry guide does not depend on the `adapters/` folder.

For other agent tools, the same three prompts cover a full cycle:

```text
Read backend-scaffold/AGENTS.md and follow its workflow to scaffold a backend in this folder.
```

```text
Follow the Verify and Write the compliance report steps of backend-scaffold/AGENTS.md.
```

```text
Add a resource <name> to this backend. Follow backend-scaffold/standard/specs/spec-005-sample-resource.md and the stack spec of the same number, and copy the existing sample resource.
```

## Folder map

| Path | Purpose |
|---|---|
| `AGENTS.md` | Entry guide for the agent. It defines the workflow and the reading order. |
| `README.md` | This guide. |
| `standard/choices.md` | Every choice, its options and its default. |
| `standard/defaults-profile.md` | The baseline answer for each choice. |
| `standard/rules/` | Twelve rules (`RULE-001` to `RULE-012`) that group the checklist items as pass/fail statements. |
| `standard/specs/` | Six language-neutral build passes (`SPEC-001` to `SPEC-006`). |
| `standard/stack-dotnet/` | The C# / .NET stack: `profile.md`, `file-map.md` and one spec per pass. |
| `checklist/` | `index.md`, nine area files, and `compliance-report-template.md`. |
| `architecture/` | `architecture.md` and decision records in `decisions/`. |
| `adapters/` | Optional per-tool helpers. Currently `claude-code/`. |

Reading order for a person who wants to understand the set: this README, `AGENTS.md`, `standard/choices.md`, `architecture/architecture.md`, `standard/specs/index.md`, then `checklist/index.md`.

## Supported stacks

Only `standard/stack-dotnet/` exists today. It applies when `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`, and it gives the library or tool for each default choice.

If you choose another language, the agent has no stack folder for it and will stop and ask. To add a stack:

1. Create `standard/stack-<name>/` with a `profile.md`, a `file-map.md`, and one spec for each of `SPEC-001` to `SPEC-006`.
2. Keep the same pass numbers and the same Done-when items as the neutral specs.
3. Put language-specific names only in the stack folder, never in the neutral documents.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| The agent stops and names a missing pass | A prerequisite pass was not built. Run that pass first, then continue. |
| The agent asks for a choice | The choice has no default. Answer it. |
| The agent asks for a replacement library | You chose an option the stack does not implement. Give the library to use, or go back to the default. |
| Many items are Not done with "no container runtime" | Docker is not installed or not running. Start Docker and ask the agent to re-run those checks. |
| Checks that name CI are recorded as `local run` | No CI system is available. The pipeline file is checked and the command runs locally. This is expected. |
| A secret-scanner item is Not done | The scanner (`gitleaks` for the baseline) is not installed. Install it, open a new shell, and re-run the item. |
| The report row count does not match the applicable items | Ask the agent to recount: applicable items are those whose trigger is satisfied by `docs/choices.md`. |
| Two runs give different results | An instruction is unclear. Note the step and fix the document so repeated runs agree. |
| The agent wants to overwrite a file | It must not. Tell it to leave the file or to fix only what does not meet the requirement. |

## Glossary

| Term | Meaning |
|---|---|
| Choice | A decision a team makes before scaffolding, with an ID and a default. |
| Effective answer | The answer in use for a choice: yours, or the default when you gave none. |
| Rule | A group of pass/fail statements that explain checklist items. |
| Spec | One build pass. Specs run in numeric order. |
| Stack folder | The language-specific implementation of the specs. |
| Checklist item | One pass/fail requirement, such as `CB-01`. |
| Trigger | The condition under which a checklist item applies. |
| Compliance report | The table that records every applicable item as Done or Not done. |
| Sample resource | The first module of `A02`, built completely as the pattern for later features. |
| Adapter | An optional helper for one agent tool. It adds convenience only. |
