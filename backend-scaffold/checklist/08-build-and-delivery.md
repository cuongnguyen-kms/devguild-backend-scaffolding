# Area 8: Build and Delivery

This file holds checklist items DEL-01, DEL-02 and DEL-05. The IDs `DEL-03` and `DEL-04` do not exist. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `DEL-01` Has a reproducible local development environment

- Level: MUST
- Trigger: Always
- Requirement: One command starts all selected local dependencies (DEV01). Only services selected in the project choices are started.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  docker compose up -d -> postgres:17 (+ redis / localstack / mailpit only if selected)
  dotnet run --project src/Acme.Orders.Api
  ```

- How to verify: A new developer runs the API using only the README.

### `DEL-02` Has the Docker image after a successful build

- Level: MUST
- Trigger: `DEV03` is not "None"
- Requirement: The DEV03 image is built only after build and tests pass. It uses a multi-stage build, a minimal pinned base image and a non-root user. It holds no secrets, has an ignore file for the build context and is tagged with the commit SHA.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  FROM mcr.microsoft.com/dotnet/sdk:<LTS> AS build
  ...
  FROM mcr.microsoft.com/dotnet/aspnet:<LTS>
  USER app
  CI: docker build -t acme-orders:${GITHUB_SHA} . (needs: build-test)
  ```

- How to verify: CI produces a tagged image. The container runs as a non-root user.

### `DEL-05` Has README and architecture docs

- Level: MUST
- Trigger: Always
- Requirement: The README has prerequisites, how to run, how to test, a configuration table and the project structure. `docs/architecture.md` has a diagram and the key decisions. Each key decision is one decision record file in `docs/decisions/`, named `adr-nnn-<topic>.md`.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  README.md sections: Prerequisites, Run locally, Tests, Configuration, Project structure
  docs/decisions/adr-001-use-postgresql.md
  ```

- How to verify: The README steps work on a clean machine (see "Terms" in `index.md`).
