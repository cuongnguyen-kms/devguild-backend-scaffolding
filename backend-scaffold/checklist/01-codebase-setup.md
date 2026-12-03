# Area 1: Codebase Setup

This file holds checklist items CB-01 to CB-08. All eight items always apply. See `index.md` for the applicability procedure.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `CB-01` Has the code base initialized

- Level: MUST
- Trigger: Always
- Requirement: A repository with the solution / projects for the selected language and framework (L01 to L03). The runtime / SDK version is pinned. The code builds and runs with one command.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  dotnet new sln -n Acme.Orders
  global.json pins the .NET SDK (LTS)
  dotnet build && dotnet run --project src/Acme.Orders.Api
  ```

- How to verify: A fresh clone (see "Terms" in `index.md`) builds and starts with the README commands.

### `CB-02` Has codebase structure / conventions

- Level: MUST
- Trigger: Always
- Requirement: Projects / folders follow the A01 architecture. The dependency direction is documented. Naming conventions (files, classes, endpoints, database tables) are written in the README.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  src/Acme.Orders.Api -> Application -> Domain
  src/Acme.Orders.Infrastructure -> Application, Domain
  tests/Acme.Orders.UnitTests, tests/Acme.Orders.IntegrationTests
  Domain references no framework or database package.
  ```

- How to verify: The README "Project structure" tree matches the repository.

### `CB-03` Has dependencies registration

- Level: MUST
- Trigger: Always
- Requirement: One composition root. Each layer / module exposes a single registration method. The entry point only calls these methods.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  builder.Services.AddApplication();
  builder.Services.AddInfrastructure(builder.Configuration);
  builder.Services.AddApi();
  ```

- How to verify: `Program.cs` contains no individual service registrations.

### `CB-04` Has typed, validated configuration

- Level: MUST
- Trigger: Always
- Requirement: Settings are bound to typed classes and validated at startup. The app fails fast on missing or invalid values.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddOptions<DatabaseOptions>()
    .BindConfiguration("Database")
    .ValidateDataAnnotations()
    .ValidateOnStart();
  ```

- How to verify: Removing a required setting stops startup with a clear message.

### `CB-05` Has sensitive data / credentials configured outside the source code (local)

- Level: MUST
- Trigger: Always
- Requirement: No secrets in source, appsettings or Dockerfiles. Local secrets come from DEV02. A placeholder example file documents every key.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;..."
  .env (git-ignored) for Docker Compose
  .env.example -> POSTGRES_PASSWORD=<change-me>
  ```

- How to verify: `.gitignore` contains `.env`. A secret scan finds nothing.

### `CB-06` Has code format configured

- Level: MUST
- Trigger: Always
- Requirement: A formatter (T06) with shared settings. CI fails when code is not formatted.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  .editorconfig (indent, naming rules, var usage)
  dotnet format --verify-no-changes
  ```

- How to verify: The CI format step passes. An unformatted change fails it.

### `CB-07` Has lint check

- Level: MUST
- Trigger: Always
- Requirement: Static analysis (T07) is enabled for all projects. Warnings are treated as errors. Strict null checking follows L04.
- Example (C# / ASP.NET Core, illustrative):

  ```xml
  <!-- Directory.Build.props -->
  <Nullable>enable</Nullable>
  <AnalysisLevel>latest-recommended</AnalysisLevel>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  ```

- How to verify: The build reports 0 warnings.

### `CB-08` Has central package / version management

- Level: SHOULD
- Trigger: Always
- Requirement: Dependency versions are defined in one place and locked.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Directory.Packages.props with <ManagePackageVersionsCentrally>true</...>
  packages.lock.json committed; CI restores with --locked-mode
  ```

- How to verify: No version attribute appears in individual project files.
