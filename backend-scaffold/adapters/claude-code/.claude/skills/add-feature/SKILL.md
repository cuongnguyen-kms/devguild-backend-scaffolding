---
name: add-feature
description: Add one more resource (service and endpoints) to a backend that is already scaffolded, by repeating the sample resource pattern. Use when the user says "add an endpoint for <resource>", "add a <resource> module" or "create a REST API for <resource>".
---

# Add Feature

This skill points to the sample resource pass (SPEC-005) in `backend-scaffold/standard/specs/` and applies it to a new module. It holds no rules of its own.

## Input

1. Module name, singular and plural (for example `Order`, `Orders`). Ask when it is not clear.
2. Fields of the resource, with type, length and whether each is required. Propose a list and ask the user to confirm it before writing any file.
3. Which field is unique. Ask when it is not clear.

## Steps

1. Read `docs/choices.md` in the project. Every choice must have an answer. Never change a choice. When a choice is missing, stop and name it.
2. Read `backend-scaffold/standard/specs/spec-005-sample-resource.md` and the spec with the same number in the stack folder named by the language choice. Follow the file map of the stack folder for every path and name.
3. Find the existing sample resource in the project. It is the first module of `A02` in `docs/choices.md`. Copy its structure, naming, mapping, validators, permissions, status codes and tests. Do not invent another pattern.
4. Check that the project builds and that the sample resource exists. When it does not, stop and run the `scaffold-backend` skill first.
5. Confirm the field list with the user.
6. Create each item of the spec for the new module. Create only what does not exist. Never overwrite an existing file and never restructure another resource. Stop and ask when a file already exists.
7. Add a migration for the new table. Do not edit an earlier migration.
8. Add the module's permissions, endpoint registration, seed rows and tests (unit and integration), the same way as the sample.
9. Build and run the tests. Fix only the files this run wrote.
10. Check the items of the spec's "Done when" list that apply to the new module. Report each as done or not done with a reason. For an item that needs a service that is not available (such as Docker), record it as Not done with the reason.
11. Report: files created and reused, the confirmed fields, the routes, the migration name, and the check results.
