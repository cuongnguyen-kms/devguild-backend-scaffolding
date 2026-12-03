# SPEC-006 (C# / ASP.NET Core): Verification and Report

ID: SPEC-006
Implements: `../specs/spec-006-verification-and-report.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET commands and files for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass or choice.

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Threshold>` | the team, or 80 when `T05` has a threshold | `80` |
| `<root-lowercase-hyphen>` | `<Root>` in lowercase, dots replaced by hyphens | `acme-orders` |

## Files created

The files of this pass are the rows of `file-map.md` with the pass SPEC-006:

```text
Dockerfile
.dockerignore
coverlet.runsettings
.github/workflows/ci.yml
.github/dependabot.yml
docs/architecture.md
docs/decisions/ (the five records named in Step 10)
docs/compliance-report.md
tests/<Root>.UnitTests/Architecture/ArchitectureTests.cs (only when T04.ARCH = "Yes")
```

`docker-compose.yml` is created in SPEC-004 Step 2 and is not created here. `docs/operations.md` is created only when `P03` is not "Prototype / proof of concept" (Step 11).

## Steps

### Tests

1. Confirm the unit test project (item 1, `T04.UNIT = "Yes"`). It uses xUnit and NSubstitute. Run it.

   ```bash
   dotnet test tests/<Root>.UnitTests
   ```

2. Confirm the integration test project (item 2, `T04.INT = "Yes"`). It starts the application with `WebApplicationFactory<Program>` and a PostgreSQL container from Testcontainers. It covers CRUD, authentication, the error format and migrations. Docker must run.

   ```bash
   dotnet test tests/<Root>.IntegrationTests
   ```

3. Collect coverage on every run (item 3, `T05`). The xUnit project template already includes the `coverlet.collector` package. Check that both test projects reference it, and add it by hand to `Directory.Packages.props` and the project file only when it is missing. Install ReportGenerator as a tool.

   ```bash
   dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
   dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults
   .tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
   ```

   Exclude the generated migration files from the coverage figure, because they are generated code and lower the figure. Create `coverlet.runsettings` at the repository root with this exclusion, and pass it with `--settings` in every coverage run (also in CI, Step 7):

   ```xml
   <RunSettings>
     <DataCollectionRunSettings>
       <DataCollectors>
         <DataCollector friendlyName="XPlat Code Coverage">
           <Configuration>
             <ExcludeByFile>**/Migrations/**/*.cs</ExcludeByFile>
           </Configuration>
         </DataCollector>
       </DataCollectors>
     </DataCollectionRunSettings>
   </RunSettings>
   ```

   The coverage figure is measured on the full suite: run `dotnet test` once on the whole solution so that the unit and integration results are merged by ReportGenerator. A figure from one test project alone is not the coverage figure. Tests skipped for a missing container runtime lower the figure; write that in the compliance report.

   Add `.tools/`, `TestResults/` and `coverage/` to `.gitignore`. With a threshold, add this property to the test projects, or a `coverlet.runsettings` file, so the run fails below it.

   ```xml
   <PropertyGroup>
     <CollectCoverage>true</CollectCoverage>
     <Threshold>80</Threshold>
     <ThresholdType>line</ThresholdType>
   </PropertyGroup>
   ```

   Skip this step when `T05` is "None".

4. Add the conditional tests (item 4).

   1. `I02` is not "None (public API)": write protected-endpoint tests. No token returns 401. A missing permission returns 403. Another user's or tenant's resource returns 404.
   2. `T04.ARCH = "Yes"`: add `NetArchTest.Rules` and write tests for the dependency directions of SPEC-001.

      ```csharp
      [Fact]
      public void Domain_does_not_depend_on_other_layers()
      {
          var result = Types.InAssembly(typeof(BaseEntity).Assembly)
              .ShouldNot().HaveDependencyOnAny("<Root>.Application", "<Root>.Infrastructure", "<Root>.Api")
              .GetResult();
          Assert.True(result.IsSuccessful);
      }
      ```

   3. `T04.E2E = "Yes"`: add a smoke test project that calls the health endpoint and one read endpoint of a deployed environment. The base URL comes from an environment variable. The pipeline runs it after each deployment.

### Delivery

5. Confirm the local environment (item 5, `DEV01`). One command starts every selected local dependency and only those.

   ```bash
   docker compose up -d
   ```

6. Write the container build (item 6, `DEV03`). Create `Dockerfile` at the repository root and `.dockerignore`. Use multi-stage images, a pinned minimal runtime image, a non-root user and no secret.

   ```text
   FROM mcr.microsoft.com/dotnet/sdk:<SDK-version> AS build
   WORKDIR /src
   COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
   COPY src/ src/
   RUN dotnet restore src/<Root>.Api --locked-mode
   RUN dotnet publish src/<Root>.Api -c Release -o /app --no-restore

   FROM mcr.microsoft.com/dotnet/aspnet:<Runtime-version> AS runtime
   WORKDIR /app
   COPY --from=build /app .
   USER $APP_UID
   ENV ASPNETCORE_URLS=http://+:8080
   EXPOSE 8080
   ENTRYPOINT ["dotnet", "<Root>.Api.dll"]
   ```

   Take both image tags from the SDK pinned in `global.json` (SPEC-001 Step 2). `<SDK-version>` is the full SDK version, for example `10.0.404`, so the SDK image is `mcr.microsoft.com/dotnet/sdk:10.0.404`. `<Runtime-version>` is the major and minor number of the SDK version, for example `10.0`, so the runtime image is `mcr.microsoft.com/dotnet/aspnet:10.0`. Do not use `latest`.

   Put `bin/`, `obj/`, `.git/`, `.env` and `TestResults/` in `.dockerignore`. Tag the image with the commit SHA. Name the image `<root-lowercase-hyphen>` (for example `acme-orders`) here, in the CI pipeline and in every command.

   ```bash
   docker build -t <root-lowercase-hyphen>:<commit-sha> .
   ```

7. Write the CI pipeline (item 7). Use the steps below in this order. A High or Critical finding fails the build. The example uses GitHub Actions. Use the format of the CI system the user chose.

   ```yaml
   steps:
     - uses: actions/checkout@v4
       with: { fetch-depth: 0 }
     - uses: actions/setup-dotnet@v4
       with: { global-json-file: global.json }
     - run: dotnet restore --locked-mode
     - run: dotnet format --verify-no-changes
     - run: dotnet build --no-restore -warnaserror
     - run: dotnet test --no-build --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults
     - uses: actions/upload-artifact@v4
       with: { name: coverage, path: TestResults }
     - run: dotnet list package --vulnerable --include-transitive
     - uses: gitleaks/gitleaks-action@v2
     - run: docker build -t <root-lowercase-hyphen>:${{ github.sha }} .
   ```

   Make the vulnerability step fail when its output holds the text `Critical` or `High`. The runner is Ubuntu, so write the step in bash:

   ```yaml
   - name: Vulnerable packages (High or Critical fail the build)
     shell: bash
     run: |
       out=$(dotnet list package --vulnerable --include-transitive)
       echo "$out"
       if echo "$out" | grep -Eq 'High|Critical'; then exit 1; fi
   ```

   Use this step in place of the plain `dotnet list package --vulnerable` line in the example. On a Windows runner, use `shell: pwsh` with `$out = dotnet list package --vulnerable --include-transitive` and `if ($out -match 'High|Critical') { exit 1 }`.

   Run the secret scan locally with `gitleaks`. Install it with `winget install gitleaks` (Windows), `brew install gitleaks` (macOS) or the release binary from the gitleaks project (Linux), then run `gitleaks detect --source .`. When it cannot be installed, record the items that need it as Not done with the reason `secret scanner not installed` (`../../checklist/index.md`, "When a check cannot run as written", item 3).

8. Schedule dependency updates (item 8). Create `.github/dependabot.yml` for the `nuget` and `docker` ecosystems with a weekly schedule.

   ```yaml
   version: 2
   updates:
     - package-ecosystem: nuget
       directory: /
       schedule: { interval: weekly }
     - package-ecosystem: docker
       directory: /
       schedule: { interval: weekly }
   ```

9. Complete the README (item 9). Its content is the section table in SPEC-002 Step 9, which includes the "Reference pattern" section that SPEC-005 writes. Check that every section of that table exists and that its steps work. Add no section that the table does not list. A new developer runs the API with only these steps.

10. Write the architecture document (item 10) in `docs/architecture.md`. Add a Mermaid diagram of the four layers and the decision records. The record file names are fixed (`file-map.md`, "`docs/decisions/`"): write the five records `adr-001-clean-architecture.md`, `adr-002-single-solution-layout.md`, `adr-003-postgresql-with-ef-core.md`, `adr-004-jwt-bearer-and-permission-policies.md` and `adr-005-envelope-and-problem-details.md`, and no other. `docs/architecture.md` links each record. Use no other folder for decision records (not `docs/adr/`).

11. Write the production notes when `P03` is not "Prototype / proof of concept" (item 11). Create `docs/operations.md` with these sections.

    1. Rollout: apply the migration script before rollout, use the readiness endpoint as the rollout gate, and give the rollback steps.
    2. Backup: frequency, retention and restore steps.
    3. Alerts: one row per critical alert with a runbook link.

### Compliance report

12. Write `docs/compliance-report.md` (item 12). Copy `../../checklist/compliance-report-template.md` and follow these steps.

    1. Open `../../checklist/index.md`. Apply the Trigger of each item to the effective answers. List the applicable items and count them.
    2. Verify each applicable item with its "How to verify" step. Use the .NET commands in the stack files for the checks.
    3. Write one row per applicable item: result, files and tests.
    4. Write each not-done item with a reason.
    5. Compare the row count with the count from step 1. They must be equal.

## Checks

Run these from the repository root. Each must pass.

1. `dotnet test` passes for the unit tests, and the unit project covers the sample service (TST-01).
2. The coverage report exists in `coverage/` after a run, and CI publishes it (TST-02).
3. `dotnet test tests/<Root>.IntegrationTests` passes (TST-03).
4. A new developer follows the README and runs the API without other help (DEL-01, DEL-05).
5. `docker build` finishes, the image has a commit SHA tag, and the container runs as non-root (DEL-02).

   ```bash
   docker run --rm --entrypoint id <root-lowercase-hyphen>:<commit-sha>
   ```

   The output shows a user ID other than 0.
6. `dotnet restore --locked-mode` passes in a fresh clone (RULE-001#15; `../../checklist/index.md`, "Terms").
7. `docs/compliance-report.md` has one row for every applicable item, and the count equals the count of applicable items (OPS-04).
8. Each conditional item that applies has its check: TST-04, TST-05, TST-06, SEC-08, OPS-01, OPS-02, OPS-03.
9. Every applicable MUST item is `Done`, or `Not done` with a reason.

## Done when

All items in the "Done when" list of the language-neutral spec pass.
