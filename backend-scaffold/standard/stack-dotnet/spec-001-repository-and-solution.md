# SPEC-001 (C# / ASP.NET Core): Repository and Solution

ID: SPEC-001
Implements: `../specs/spec-001-repository-and-solution.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET commands and files for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass.

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Module>` | first module in `A02` | `Products` |

## Files created

The files of this pass are the rows of `file-map.md` with the pass SPEC-001: the root files, the six project files (`.csproj`) and their `packages.lock.json` files, `src/<Root>.Api/Properties/launchSettings.json`, the placeholder `DependencyInjection.cs` of each layer, `Program.cs`, `README.md`, `.gitattributes` and `tests/<Root>.IntegrationTests/AssemblyInfo.cs`.

## Steps

1. Initialize the repository.

   ```bash
   git init
   dotnet new gitignore
   ```

2. Pin the SDK (`L02`). Create `global.json` at the repository root. Pin the highest installed SDK of the current LTS major version (the LTS major version is 10 at the time of writing).

   1. List the installed SDKs.

      ```bash
      dotnet --list-sdks
      ```

   2. Take the highest version whose first number is the LTS major version, for example `10.0.404`. Call it `<SDK-version>`. If no such SDK is installed, stop and tell the user to install it.
   3. Create the file.

      ```bash
      dotnet new globaljson --sdk-version <SDK-version> --roll-forward latestFeature
      ```

   Use `<SDK-version>` again wherever a later step or file names the SDK version (Dockerfile, CI). When `L02` is not "Current LTS", use the version the user gave.

3. Create the solution and the projects. The layer folders follow `A01 = "Clean Architecture"`. SDK 10 creates the solution file `<Root>.slnx`. An older SDK creates `<Root>.sln`. Use the file name that exists in later commands. The commands below use `<Root>.slnx`.

   ```bash
   dotnet new sln -n <Root>
   dotnet new webapi -n <Root>.Api -o src/<Root>.Api
   dotnet new classlib -n <Root>.Application -o src/<Root>.Application
   dotnet new classlib -n <Root>.Domain -o src/<Root>.Domain
   dotnet new classlib -n <Root>.Infrastructure -o src/<Root>.Infrastructure
   dotnet new xunit -n <Root>.UnitTests -o tests/<Root>.UnitTests
   dotnet new xunit -n <Root>.IntegrationTests -o tests/<Root>.IntegrationTests
   dotnet sln <Root>.slnx add src/<Root>.Api src/<Root>.Application src/<Root>.Domain src/<Root>.Infrastructure tests/<Root>.UnitTests tests/<Root>.IntegrationTests
   ```

   Use the test framework named by `T01`. The command above is for xUnit.

   Remove the template's sample code. Delete the sample forecast endpoint (the `WeatherForecast` record and its `MapGet` call in `Program.cs`), the `<Root>.Api.http` file, the `Class1` class in each class library and the `UnitTest1` class in each test project. Leave `Program.cs` with the calls of Step 8 only. No sample code of the template remains after this step.

4. Add the project references. These are the only allowed directions. Api references Infrastructure for the composition root only: `Program.cs` calls `AddInfrastructure`, and no other Api file uses an Infrastructure type.

   ```bash
   dotnet add src/<Root>.Api reference src/<Root>.Application src/<Root>.Domain src/<Root>.Infrastructure
   dotnet add src/<Root>.Infrastructure reference src/<Root>.Application src/<Root>.Domain
   dotnet add src/<Root>.Application reference src/<Root>.Domain
   dotnet add tests/<Root>.UnitTests reference src/<Root>.Application src/<Root>.Domain
   dotnet add tests/<Root>.IntegrationTests reference src/<Root>.Api src/<Root>.Infrastructure
   ```

   The Domain project references no other project and no framework or database package.

   Integration tests use internal types of Api and of Infrastructure. Add this `ItemGroup` to both `src/<Root>.Api/<Root>.Api.csproj` and `src/<Root>.Infrastructure/<Root>.Infrastructure.csproj`.

   ```xml
   <ItemGroup>
     <InternalsVisibleTo Include="<Root>.IntegrationTests" />
   </ItemGroup>
   ```

   Both test projects also get a `Using` entry for xUnit, so test files need no `using Xunit;` line.

   ```xml
   <ItemGroup>
     <Using Include="Xunit" />
   </ItemGroup>
   ```

5. Set the shared build properties (`L04`, `T07`). Create `Directory.Build.props` at the repository root.

   ```xml
   <Project>
     <PropertyGroup>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
       <AnalysisLevel>latest-recommended</AnalysisLevel>
       <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
     </PropertyGroup>
   </Project>
   ```

6. Set central package version management (CB-08). Follow these steps in order.

   1. Create `Directory.Packages.props` at the repository root with the content below. The versions were proven to build together with SDK 10. Do not use other versions unless a package is missing from the list. Then take the latest stable version that supports the SDK and add it to this file.

      ```xml
      <Project>
        <PropertyGroup>
          <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
        </PropertyGroup>
        <ItemGroup>
          <PackageVersion Include="Asp.Versioning.Mvc.ApiExplorer" Version="10.2.1" />
          <PackageVersion Include="AspNetCore.HealthChecks.NpgSql" Version="9.0.0" />
          <PackageVersion Include="coverlet.collector" Version="6.0.4" />
          <PackageVersion Include="FluentValidation" Version="12.2.0" />
          <PackageVersion Include="FluentValidation.DependencyInjectionExtensions" Version="12.2.0" />
          <PackageVersion Include="Kralizek.Extensions.Configuration.AWSSecretsManager" Version="2.0.0" />
          <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.15" />
          <PackageVersion Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.15" />
          <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.15" />
          <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.15" />
          <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.15" />
          <PackageVersion Include="Microsoft.Extensions.Configuration.Abstractions" Version="10.0.15" />
          <PackageVersion Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="10.0.15" />
          <PackageVersion Include="Microsoft.Extensions.Hosting.Abstractions" Version="10.0.15" />
          <PackageVersion Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
          <PackageVersion Include="Microsoft.Extensions.Options.DataAnnotations" Version="10.0.15" />
          <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
          <PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.4" />
          <PackageVersion Include="NSubstitute" Version="6.2.0" />
          <PackageVersion Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.21.0" />
          <PackageVersion Include="OpenTelemetry.Extensions.Hosting" Version="1.21.0" />
          <PackageVersion Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
          <PackageVersion Include="OpenTelemetry.Instrumentation.EntityFrameworkCore" Version="1.21.0-beta.2" />
          <PackageVersion Include="OpenTelemetry.Instrumentation.Http" Version="1.21.0" />
          <PackageVersion Include="Riok.Mapperly" Version="4.3.1" />
          <PackageVersion Include="Serilog.AspNetCore" Version="10.0.0" />
          <PackageVersion Include="Swashbuckle.AspNetCore.SwaggerUI" Version="10.3.1" />
          <PackageVersion Include="Testcontainers.PostgreSql" Version="4.17.0" />
          <PackageVersion Include="xunit" Version="2.9.3" />
          <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.4" />
        </ItemGroup>
      </Project>
      ```

   2. Write the package references of each project directly in its final form, with no `Version` attribute: `<PackageReference Include="xunit" />`. Replace the package `ItemGroup` that `dotnet new` wrote with the lines in the table. Do not write a package and then edit it. You may rewrite a template project file in full (replace the whole file with the final text); keep the target framework, the project references of Step 4 and the `InternalsVisibleTo` group. A project that the table does not list has no package. Add a row's package in the pass named in the last column; the test projects get all their packages now. The packages `Microsoft.NET.Test.Sdk` (the test host) and `Microsoft.AspNetCore.Mvc.Testing` are pinned in `Directory.Packages.props` (6.1).

      | Project | PackageReference entries | Added in |
      |---|---|---|
      | `<Root>.Api` | `Asp.Versioning.Mvc.ApiExplorer`, `FluentValidation.DependencyInjectionExtensions`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.AspNetCore.OpenApi`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `Serilog.AspNetCore`, `Swashbuckle.AspNetCore.SwaggerUI` | SPEC-003 |
      | `<Root>.Api` | `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets` all (the migration tool needs it) | SPEC-004 |
      | `<Root>.Application` | `Microsoft.Extensions.DependencyInjection.Abstractions` (the placeholder `AddApplication` of Step 8 needs it) | SPEC-001 |
      | `<Root>.Application` | `FluentValidation`, `FluentValidation.DependencyInjectionExtensions`, `Riok.Mapperly` | SPEC-002 and SPEC-003 |
      | `<Root>.Domain` | none | |
      | `<Root>.Infrastructure` | `Microsoft.Extensions.Configuration.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions` (the placeholder `AddInfrastructure` of Step 8 needs both) | SPEC-001 |
      | `<Root>.Infrastructure` | `Kralizek.Extensions.Configuration.AWSSecretsManager`, `Microsoft.Extensions.Hosting.Abstractions`, `Microsoft.Extensions.Options.DataAnnotations` | SPEC-002 |
      | `<Root>.Infrastructure` | `Microsoft.Extensions.Http.Resilience` (the typed HTTP client lives in Infrastructure, SPEC-003 Packages) | SPEC-003 or SPEC-005 |
      | `<Root>.Infrastructure` | `AspNetCore.HealthChecks.NpgSql`, `Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `OpenTelemetry.Instrumentation.EntityFrameworkCore` | SPEC-004 |
      | `<Root>.UnitTests` | `coverlet.collector`, `Microsoft.NET.Test.Sdk`, `NSubstitute`, `xunit`, `xunit.runner.visualstudio` | SPEC-001 |
      | `<Root>.IntegrationTests` | `coverlet.collector`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.NET.Test.Sdk`, `Testcontainers.PostgreSql`, `xunit`, `xunit.runner.visualstudio` (this is the full list: add no other package, and none is missing) | SPEC-001 |

      The integration test project references Api and Infrastructure (Step 4). Application and Domain reach it through them.

      The `Microsoft.EntityFrameworkCore.Design` entry has two child elements:

      ```xml
      <PackageReference Include="Microsoft.EntityFrameworkCore.Design">
        <PrivateAssets>all</PrivateAssets>
        <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      </PackageReference>
      ```

   3. Add a package to a project by hand. Add `<PackageReference Include="<Name>" />` to the project file, and make sure `Directory.Packages.props` has a `PackageVersion` entry for `<Name>`. Do not run `dotnet add package` under central package management: it writes `Version="*"` into the project file and the restore fails with NU1011.
   4. Enable the lock file in `Directory.Build.props` with `<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>`. Run `dotnet restore` and commit the generated `packages.lock.json` files.

7. Configure the formatter (`T06`). Create `.editorconfig` at the repository root with indent size, naming rules and `var` usage. Set analyzer rule severities here as needed. Start the file with these lines, because every file is written with LF line endings and the format check fails on any other ending.

   ```text
   root = true

   [*]
   charset = utf-8
   end_of_line = lf
   insert_final_newline = true
   trim_trailing_whitespace = true
   indent_style = space
   indent_size = 4

   [*.{json,yml,yaml,md,props,csproj,xml}]
   indent_size = 2
   ```

   Add the exception for test code to `.editorconfig`. The sample test names use underscores (`Create_returns_response_when_request_is_valid`), and analyzer rule CA1707 fails the build under warnings as errors.

   ```ini
   [tests/**/*.cs]
   dotnet_diagnostic.CA1707.severity = none
   ```

   Write every file of the repository with LF line endings, whatever the operating system. Tools on Windows write CRLF by default, and `.editorconfig` demands LF. So create `.gitattributes` at the repository root with this one line. It makes git store and check out text files with LF.

   ```text
   * text=auto eol=lf
   ```

8. Add one composition root (CB-03). `src/<Root>.Api/Program.cs` holds only registration and pipeline calls. The setup code of the logging, the secret store, the startup log and the seeding lives in named extension methods in the Api project. Later passes write them, and `Program.cs` calls them in this order (the final text of `Program.cs` is in SPEC-002 Step 2).

   | Call | Defined in | Written by |
   |---|---|---|
   | `builder.AddDeployedSecrets()` | `src/<Root>.Api/Secrets/DeployedSecretsExtensions.cs` | SPEC-002 |
   | `builder.AddApiLogging()` | `src/<Root>.Api/Logging/LoggingExtensions.cs` | SPEC-003 |
   | `app.LogStartup()` | `src/<Root>.Api/Logging/StartupLog.cs` | SPEC-002 |
   | `app.UseApi()` | `src/<Root>.Api/ApiPipeline.cs` | SPEC-003 |
   | `await app.SeedDevelopmentDataAsync()` | `src/<Root>.Api/Seeding/SeedingExtensions.cs` | SPEC-004 |

   In this pass `Program.cs` holds the three registration calls below and nothing else. Create the three methods as empty placeholders in the files that SPEC-002 names: `src/<Root>.Application/DependencyInjection.cs`, `src/<Root>.Infrastructure/DependencyInjection.cs` and `src/<Root>.Api/DependencyInjection.cs`. Each method returns `services` and does nothing else. SPEC-001 creates the placeholders. SPEC-002 replaces their bodies and does not rename the files or the methods.

   ```csharp
   builder.Services.AddApplication();
   builder.Services.AddInfrastructure(builder.Configuration);
   builder.Services.AddApi();
   ```

   Create `tests/<Root>.IntegrationTests/AssemblyInfo.cs` with the line below. The integration tests that capture log events share one static logger and one sink, so test classes must not run in parallel. Without the line, log-capturing tests fail at random.

   ```csharp
   [assembly: CollectionBehavior(DisableTestParallelization = true)]
   ```

9. Add a typed settings placeholder (CB-04). Bind a settings class with `AddOptions<T>().BindConfiguration("<Section>").ValidateDataAnnotations().ValidateOnStart()`. The class holds no default values. Defaults live in `appsettings.json`. SPEC-002 Step 3 gives the full rule and an example.

10. Set up secrets handling (CB-05, `DEV02`).

    ```bash
    dotnet user-secrets init --project src/<Root>.Api
    ```

    Add `.env` to `.gitignore`. Create `.env.example` with one placeholder per key, for example `POSTGRES_PASSWORD=<change-me>`.

    Local settings reach `dotnet run` in two ways only. A secret goes in user secrets (`dotnet user-secrets set`). A non-secret setting goes in `appsettings.Development.json`. The `.env` file is read only by `docker compose`: `dotnet run` does not read it. SPEC-002 Steps 4 and 5 give the details.

11. Write the README (CB-01, CB-02). Write the sections that the list in SPEC-002 Step 9 marks as SPEC-001. That list is the only README content list. Use these commands in the README.

    ```bash
    dotnet build
    dotnet run --project src/<Root>.Api --launch-profile http
    dotnet test
    ```

## Checks

Run these from the repository root. Each must pass.

1. `dotnet build` finishes with 0 warnings and 0 errors (CB-01, CB-07).
2. `dotnet format --verify-no-changes` passes (CB-06).
3. `dotnet run --project src/<Root>.Api --launch-profile http` starts (CB-01).
4. Removing a required setting stops startup with a clear message (CB-04).
5. No `Version` attribute appears in `PackageReference` entries of project files (CB-08).
6. `.gitignore` contains `.env` (CB-05).

## Done when

All items in the "Done when" list of the language-neutral spec pass: CB-01 to CB-08.
