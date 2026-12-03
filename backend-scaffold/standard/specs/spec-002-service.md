# SPEC-002: Service

ID: SPEC-002
Pass: second build pass
Language: neutral. The stack folder for the chosen language gives the commands and file names (see `../stack-dotnet/` for the baseline).
Rules applied: RULE-001, RULE-002

## Purpose

Turn the empty structure from SPEC-001 into a service that starts, takes configuration, and answers a first liveness request. After this pass the service runs but holds no feature code.

## Prerequisites

1. SPEC-001 is done: its Done-when list passes.
2. `A01`, `L01` to `L04` and `DEV02` have effective answers.
3. `P02` gives the root name. Write it as `<Root>`.

If a prerequisite is missing, stop and name the missing pass or choice in your message to the user. Do not guess a value.

## Rule: create only what does not exist

Create each item only if it does not already exist. If an item exists and meets the requirement, leave it. If it exists and does not meet the requirement, fix it and note the change in the compliance report. Never overwrite user files.

## Items created

1. The registration entry point of each layer (Domain, Application, Infrastructure, Api). Each one replaces the placeholder from SPEC-001 and registers what its layer owns. (RULE-001#8)
2. The composition root in the Api project. It calls the four entry points in order and registers no individual service. (RULE-001#7, RULE-001#8)
3. Typed settings structures, one per configuration section. Each is bound from configuration, validated at startup, and fails fast with a message that names the missing or invalid key. A settings structure holds no default values: defaults live in the base configuration file. (RULE-002#1, RULE-002#2)
4. Configuration files per environment: a base file, Development, Staging and Production. Staging and Production hold no secret value. (RULE-002#8)
5. The local secrets setup chosen in `DEV02`, an example file that lists every secret key with placeholder values, and an ignore rule for the file with real values. (RULE-002#4, RULE-002#5, RULE-002#6)
6. The way deployed environments read secrets from the store chosen in `SEC03`. Create the settings keys and the loading code. Do not create the store. The loading code runs outside Development only, and the cloud SDK stays in the Infrastructure layer. (RULE-002#7)
7. A liveness endpoint that tests the process only and returns 200. This is the first request the service answers. It is created once, in its final form. SPEC-003 keeps it unchanged and adds the readiness endpoint.
8. A startup log line with the environment name and the application version.
9. The README sections marked SPEC-002 in the README content list of the stack file. That list is the only README content list. It covers the run command, the test command, the configuration table (one row per setting: key, purpose, required, default) and the updated project structure tree.

## Leaves behind

1. A service that starts with one command and answers the liveness request.
2. Layers that stay free of framework and database references in Domain, with every dependency direction from SPEC-001 intact.
3. Settings that fail fast, and a secrets setup that keeps secrets out of source files.
4. A README whose configuration table lists every setting.

## Done when

Each line is a pass/fail statement. See `../../checklist/01-codebase-setup.md` and `../../checklist/index.md` for the full item text.

1. CB-02: the README project structure tree matches the repository, and the Domain project references no framework or database package.
2. CB-03: the application entry point calls the layer entry points and registers no individual service.
3. CB-04: removing one required setting stops startup with a message that names the key.
4. OBS-04 (liveness part): the liveness request returns 200 while the process runs. The readiness check is added in SPEC-003.
5. The configuration table in the README has one row for every settings key, and the example secrets file has one placeholder for every secret key.
6. The build still reports 0 warnings (CB-07) and the format check still passes (CB-06).

## Next pass

SPEC-003 adds the cross-cutting concerns. It states this pass as its prerequisite.
