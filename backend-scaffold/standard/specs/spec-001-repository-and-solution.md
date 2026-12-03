# SPEC-001: Repository and Solution

ID: SPEC-001
Pass: first build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).

## Purpose

Create the repository and the project structure that every later pass builds on. After this pass the code base builds and runs with one command, and holds no features yet.

## Prerequisites

1. Every choice in `../choices.md` has an effective answer, recorded in `docs/choices.md` of the new project (see `../choices.md`, Rules). Choices without a default (P01, P02, P03, A02, SEC02) were asked of the user.
2. `P02` gives the root name. Write it as `<Root>` below.
3. `A02` gives the modules. The first module is `<Module>`.
4. `A01`, `L01` to `L04`, `T06`, `T07`, `DEV02` have effective answers.

If a prerequisite is missing, stop. Name the missing pass or choice in your message to the user. Do not guess a value.

## Architecture terms

Layers: Domain, Application, Infrastructure, Api.

Dependency directions:

1. Api depends on Application and Domain. Api also references Infrastructure for the composition root only. No other Api file uses an Infrastructure type.
2. Infrastructure depends on Application and Domain.
3. Application depends on Domain.
4. Domain depends on nothing.

Folders (create them under the repository root):

1. `src/<Root>.Api`
2. `src/<Root>.Application`
3. `src/<Root>.Domain`
4. `src/<Root>.Infrastructure`
5. `tests/<Root>.UnitTests`
6. `tests/<Root>.IntegrationTests`

## Rule: create only what does not exist

Check each item before you create it. If it exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

1. A repository with version control initialized and a root ignore file.
2. A solution and the projects for the folders above, laid out for `A01`. Remove the template's sample code (sample endpoint, request file and placeholder classes). The projects hold no code of their own after this pass.
3. The runtime version pinned, following `L02`. Pin the highest installed version of the chosen release line.
4. A README with the sections that the README content list in SPEC-002 marks as SPEC-001. That list is the only README content list.
5. One composition root in the Api project. Each layer exposes one registration entry point. The composition root only calls these entry points. This pass creates empty placeholders that SPEC-002 replaces.
6. A typed settings placeholder, validated at startup. It fails fast when a required value is missing. Default values live in the configuration files, not in the settings structure.
7. Secrets handling files: the local secrets setup from `DEV02`, an example file listing every key with placeholder values, and an ignore rule for the real secrets file.
8. Formatter configuration with shared settings (`T06`), including one line ending (LF) for every file.
9. Lint / static analysis configuration for all projects (`T07`). Warnings are errors. Strict null checking follows `L04`.
10. Central dependency version management, with versions locked in one place.

## Leaves behind

1. A repository that builds and starts with the README commands.
2. Empty layer projects with the dependency directions above and no feature code.
3. Test projects that exist and run, with no tests beyond a placeholder.
4. Configuration, secrets and quality tooling in place for every later pass.

## Done when

Each line is a pass/fail statement. See `../../checklist/01-codebase-setup.md` for the full item text.

1. CB-01: a fresh clone builds and starts with the README commands, and the runtime version is pinned.
2. CB-02: the README project structure tree matches the repository, and the dependency directions are documented.
3. CB-03: the entry point contains no individual service registrations.
4. CB-04: removing a required setting stops startup with a clear message.
5. CB-05: the ignore file excludes the secrets file, and a secret scan finds nothing.
6. CB-06: the format check passes, and an unformatted change fails it.
7. CB-07: the build reports 0 warnings.
8. CB-08: no version appears in individual project files.

## Next pass

Later passes add the API, data, security, observability and test items. Each later pass states this pass as its prerequisite.
