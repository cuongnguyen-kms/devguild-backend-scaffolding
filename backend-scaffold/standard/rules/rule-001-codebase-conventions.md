# RULE-001: Codebase Conventions

Checklist items: CB-01, CB-02, CB-03, CB-06, CB-07, CB-08
Conditions: Always

## Purpose

Set up the repository, its structure, the composition root, the formatter, the static analysis and the dependency version management. Every later rule builds on this layout.

## Rules

1. RULE-001#1 The repository holds the projects for the chosen language and framework (L01, L03) and pins the runtime version (L02). (CB-01)
2. RULE-001#2 A fresh clone builds and starts with the commands written in the README, and the build and start each need one command. (CB-01)
3. RULE-001#3 The projects and folders follow the chosen architecture (A01) and the layout in `backend-scaffold/architecture/architecture.md`. (CB-02)
4. RULE-001#4 The README documents the dependency direction between layers and the naming conventions for files, types, endpoints and database tables. (CB-02)
5. RULE-001#5 The Domain layer references no framework package and no database package. (CB-02)
6. RULE-001#6 The README contains a "Project structure" tree that matches the repository. (CB-02)
7. RULE-001#7 There is one composition root, in the Api layer. (CB-03)
8. RULE-001#8 Each layer or module exposes one registration entry point. The application entry point calls these entry points and registers no individual service itself. (CB-03)
9. RULE-001#9 A formatter (T06) runs with settings shared by the whole repository. (CB-06)
10. RULE-001#10 The CI pipeline runs the formatter in verify mode and fails when any file is not formatted. (CB-06)
11. RULE-001#11 Static analysis (T07) is enabled for every project. (CB-07)
12. RULE-001#12 Compiler or analyzer warnings are treated as errors, and strict null or type checking is on as chosen in L04. (CB-07)
13. RULE-001#13 A build reports zero warnings. (CB-07)
14. RULE-001#14 Dependency versions are declared in one place and locked. (CB-08)
15. RULE-001#15 The lock file is committed and CI restores dependencies in locked mode. (CB-08)
16. RULE-001#16 No individual project declares its own dependency version. (CB-08)

## How to verify

- CB-01 (MUST): a fresh clone builds and starts with the README commands.
- CB-02 (MUST): the README "Project structure" tree matches the repository.
- CB-03 (MUST): the application entry point contains no individual service registrations.
- CB-06 (MUST): the CI format step passes, and an unformatted change fails it.
- CB-07 (MUST): the build reports 0 warnings.
- CB-08 (SHOULD): no version appears in individual project files.

## Baseline profile

- L01 = "C# / .NET", L02 = "Current LTS", L03 = "ASP.NET Core Web API", L04 = "Strict (nullable / strict types + warnings as errors)".
- A01 = "Clean Architecture" (a departure from the spreadsheet default, recorded in `defaults-profile.md`). Alternatives: Layered architecture, Modular monolith, Vertical slice, Microservices.
- T06 and T07 baselines are the first option listed for each in `choices.md` (the formatter and the analyzers of the baseline stack). Alternatives for other stacks: Spotless, ktlint, Prettier, Ruff, gofmt, Checkstyle, detekt, ESLint, golangci-lint.
- Stack details live in `backend-scaffold/standard/stack-dotnet/`.
