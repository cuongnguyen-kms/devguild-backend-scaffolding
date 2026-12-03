# Backend Architecture Guide

## Purpose

This guide defines the layers, dependency directions, folder layout and naming rules for a scaffolded backend. It is language-neutral. A coding agent reads it before creating any project, folder or file.

How to use this guide:

1. Read the choices in `backend-scaffold/standard/choices.md`. Use `backend-scaffold/standard/defaults-profile.md` for any choice the user did not answer.
2. Create the layout in "Solution and folder layout" for the chosen architecture (A01).
3. Apply the dependency rules in "Allowed dependencies". Treat each rule as pass/fail.
4. Name every project, folder, file, endpoint and table with the rules in "Naming rules".
5. Record departures from this guide as a decision record in `decisions/`.

The baseline is Clean Architecture (A01 = "Clean Architecture"). The decision is in `decisions/adr-001-clean-architecture-baseline.md`.

## Layers

| Layer | Owns | Must not contain |
|---|---|---|
| Domain | Entities, value objects, business rules, domain errors | Framework types, database types, serialization attributes, any reference to another layer |
| Application | Use cases, interfaces for repositories and external services, request and response mapping contracts, application errors | Database access code, HTTP types, cloud SDK types |
| Infrastructure | Persistence, external service clients, messaging, secret store adapters. Implements the interfaces declared in Application | Business rules, HTTP endpoints |
| Api | Endpoints, request validation, error and response formatting, authentication wiring, calls to the composition root | Business rules, data access code, entities in responses |

## Allowed dependencies

Each layer may reference only the layers listed here.

| Layer | May reference |
|---|---|
| Api | Application, Domain |
| Infrastructure | Application, Domain |
| Application | Domain |
| Domain | Nothing |

```mermaid
graph TD
    Api --> Application
    Api --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Text fallback:

1. Api points to Application and Domain.
2. Infrastructure points to Application and Domain.
3. Application points to Domain.
4. Domain points to nothing.
5. Api never points to Infrastructure, except in the composition root (see below).

Rules that follow from the directions:

- Domain has no reference to a framework or a database. (Checklist CB-02.)
- Cloud SDKs appear only in Infrastructure. (Checklist INT-08.)
- No entity is returned from the API. Api maps every result to a response contract. (Checklist API-08.)
- A test verifies the dependency directions. The dependency rules are enforced, see `decisions/adr-003-enforced-dependency-rules.md`.

## Solution and folder layout

Placeholders:

- `<Root>` is the answer to choice P02 (solution or root package name).
- `<Module>` is the singular entity name of the first module listed in the answer to choice A02. The module folder uses the plural name from A02 (see Naming rules). Each further module repeats the same structure.

Baseline layout (A01 = "Clean Architecture"):

```text
<repository-root>/
  src/
    <Root>.Api/
    <Root>.Application/
    <Root>.Domain/
    <Root>.Infrastructure/
  tests/
    <Root>.UnitTests/
    <Root>.IntegrationTests/
```

Inside each project, group files by module folder (`<Module-plural>`) first, then by kind. Example for Application:

```text
src/<Root>.Application/
  <Module-plural>/
    UseCases/
    Contracts/
    Interfaces/
```

The solution root file and the build tool files are stack-specific. They are defined in the stack folder, for example `backend-scaffold/standard/stack-dotnet/`. See `decisions/adr-002-single-solution-layout.md` and `decisions/adr-005-neutral-core-separate-stack.md`.

### Composition root

There is exactly one composition root. It lives in the Api project. It is the only place that wires Application interfaces to Infrastructure implementations. (Checklist CB-03.)

Procedure:

1. Api startup calls one registration entry point per layer.
2. Infrastructure exposes its registration entry point.
3. Application exposes its registration entry point.
4. No other project builds the dependency graph.

## Naming rules

| Item | Rule | Example |
|---|---|---|
| Project | `<Root>.<Layer>` | `<Root>.Application` |
| Test project | `<Root>.<Kind>Tests` | `<Root>.UnitTests` |
| Entity type | PascalCase, singular form of the A02 name | `<Module>` (A02 "products": `Product`) |
| Module folder | PascalCase, plural form of the A02 name, same in every project | `<Module-plural>` (A02 "products": `Products`) |
| File | One main type per file. File name equals the type name. The stack folder holds one file map that lists every file and names the few files that group small related types on purpose (for example the requests and response of one module). Create no file the map does not list | `Create<Module>UseCase` |
| Endpoint path | Style from choice API10. Baseline is kebab-case. Plural resource names, no verbs | `/api/v1/<module-plural>/{id}` (A02 "products": `/api/v1/products/{id}`) |
| Database table | snake_case, plural | `<module_plural>` |
| Database column | snake_case | `created_at` |
| Document or folder in `backend-scaffold/` | Lowercase with hyphens | `adr-001-clean-architecture-baseline.md` |

If the user picks another API10 style (camelCase or snake_case), apply it to every endpoint path segment and keep the rest unchanged.

## Request flow

One request to create a `<Module>` item flows as follows:

1. Api receives the HTTP request and validates its shape.
2. Api maps the request to an Application command.
3. Application runs the use case. It calls Domain rules on the entity.
4. Application calls a repository interface that it declares.
5. Infrastructure implements the repository and writes to the database.
6. Application returns a result contract. It never returns an entity.
7. Api maps the result to a response contract, formats the success or error response and returns it.

Each arrow stays inside the allowed dependency directions. Infrastructure is reached only through the interface.

## A01 option mapping

Every option of choice A01 uses the same four layers and the same dependency rules. Only the folder tree changes.

| A01 option | What changes in the folder tree |
|---|---|
| Layered architecture | Same four projects. Folders inside each project group files by technical kind only (no module folder). The dependency rules still apply. This is the spreadsheet default. |
| Clean Architecture | Baseline. The layout in "Solution and folder layout". Domain at the center. Use cases in Application. |
| Modular monolith | One module folder per module of A02, each holding its own four layers (`src/<Module-plural>/<Root>.<Module-plural>.Api`, `.Application`, `.Domain`, `.Infrastructure`). Modules talk through Application contracts only. One host project holds the composition root. |
| Vertical slice | Feature folders inside Application and Api (`src/<Root>.Application/<Module-plural>/<Feature>/`). Each folder holds the request, handler and response of one feature. Domain and Infrastructure keep the baseline layout. |
| Microservices | One solution root per service, each with the same four layers and its own tests. Shared contracts go in a separate shared folder (`shared/<Root>.Contracts/`). No service references another service's projects. |

"Recommend for me" is not an architecture. When the user picks it, use Clean Architecture.

## Baseline versus alternative

The spreadsheet defaults and the Demo differ in a few choices. The baseline column is what `defaults-profile.md` uses. Every alternative stays selectable by changing the choice answer.

| Choice ID | Baseline (used by defaults-profile.md) | Alternative (Demo or other option) | Remains selectable |
|---|---|---|---|
| A01 | Clean Architecture (departure from the spreadsheet default, Layered architecture) | Layered architecture, Modular monolith, Vertical slice, Microservices | Yes. See "A01 option mapping". |
| D02 | ORM (EF Core / JPA / Prisma / SQLAlchemy) | Thin repository layer with no ORM (SQL-first) | Yes. Choose "SQL-first (Dapper / jOOQ / sqlc)". |
| I01 | Pluggable JWT / OIDC (provider chosen per deployment) | Authentication deferred | Yes. Choose "No user login" now, or add authentication later as its own pass. |
| I02 | Permission / policy-based | Authorization deferred with authentication | Yes. Choose the matching I02 option. |
| API03 | Standard envelope (data + meta) | `{httpStatus, data}` success envelope | Yes. Choose "Existing contract" and describe the envelope in the notes of API03. |
| API04 | ProblemDetails (RFC 9457) | `{httpStatus, errorCode, msg}` error envelope | Yes. Choose "Custom error envelope" and describe it in the notes of API04. |

Rules:

1. Use the baseline when the user gives no answer.
2. Use the alternative only when the user selects it.
3. Do not mix: an alternative changes only its own choice.
