# SPEC-002 (C# / ASP.NET Core): Service

ID: SPEC-002
Implements: `../specs/spec-002-service.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET commands and files for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass.

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Module>` | first module in `A02` | `Products` |
| `<Section>` | one name per settings class | `Database` |

## Files created or changed

The files of this pass are the rows of `file-map.md` with the pass SPEC-002. They are:

```text
src/<Root>.Api/Program.cs
src/<Root>.Api/DependencyInjection.cs
src/<Root>.Api/Logging/StartupLog.cs
src/<Root>.Api/Secrets/DeployedSecretsExtensions.cs
src/<Root>.Api/Settings/SecretsSettings.cs
src/<Root>.Api/Settings/ShutdownSettings.cs
src/<Root>.Infrastructure/Secrets/SecretStoreExtensions.cs
src/<Root>.Api/appsettings.json (and Development, Staging, Production)
src/<Root>.Application/DependencyInjection.cs
src/<Root>.Infrastructure/DependencyInjection.cs
.env.example
README.md
```

## Steps

1. Replace the bodies of the three placeholder methods that SPEC-001 created. Keep the files and the method names. Each method registers what its layer owns. Add a fourth for Domain only if Domain owns a registration. (Item 1)

   | Layer | File | Method |
   |---|---|---|
   | Application | `src/<Root>.Application/DependencyInjection.cs` | `AddApplication(this IServiceCollection services)` |
   | Infrastructure | `src/<Root>.Infrastructure/DependencyInjection.cs` | `AddInfrastructure(this IServiceCollection services, IConfiguration configuration)` |
   | Api | `src/<Root>.Api/DependencyInjection.cs` | `AddApi(this IServiceCollection services)` |

   Domain registers nothing and holds no reference to a framework or database package.

2. Keep `src/<Root>.Api/Program.cs` as the composition root. It holds only registration and pipeline calls and registers no individual service. The logging setup, the secret store, the startup log and the seeding are not written in `Program.cs`: each lives in a named extension method (SPEC-001 Step 8 lists the files). Write each call in `Program.cs` when the pass that writes its method is done. After SPEC-004 the file reads exactly: (Item 2)

   ```csharp
   var builder = WebApplication.CreateBuilder(args);

   builder.AddDeployedSecrets();
   builder.AddApiLogging();
   builder.Services.AddApplication();
   builder.Services.AddInfrastructure(builder.Configuration);
   builder.Services.AddApi();

   var app = builder.Build();
   app.LogStartup();
   app.UseApi();
   await app.SeedDevelopmentDataAsync();
   await app.RunAsync();

   public partial class Program;
   ```

   `UseApi` is an extension method in the Api project that builds the pipeline. SPEC-003 fills it. `AddApiLogging` is written in SPEC-003 Step 17, `LogStartup` in Step 8 below, `AddDeployedSecrets` in Step 6 below and `SeedDevelopmentDataAsync` in SPEC-004 Step 11. The `partial class Program` line lets integration tests start the application.

3. Add one settings class per configuration section. Put each class in its own file in the `Settings/` folder of the layer that owns the section (`file-map.md`). Follow these rules. (Item 3)

   1. A settings class holds no default values. Write every default in `appsettings.json`.
   2. Mark every property `required` and add a data annotation (`[Range]`, `[Required]`, `[Url]` and so on). The one exception is `SecretsSettings` (Step 6): its properties are not `required`, because Development leaves them empty.
   3. A key that has no safe default (a secret or a connection string) is an empty string in `appsettings.json` and carries `[Required]`. A user secret, an environment variable or the secret store supplies the value. `ExternalReference:ApiKey` is such a key (Step 4).

   ```csharp
   public sealed class ShutdownSettings
   {
       public const string SectionName = "Shutdown";

       [Range(1, 300)]
       public required int TimeoutSeconds { get; init; }
   }
   ```

   ```json
   "Shutdown": { "TimeoutSeconds": 30 }
   ```

   Bind each class in the registration method of its layer.

   ```csharp
   services.AddOptions<ShutdownSettings>()
       .BindConfiguration(ShutdownSettings.SectionName)
       .ValidateDataAnnotations()
       .ValidateOnStart();
   ```

   A missing or invalid key stops startup with an `OptionsValidationException`. The message names the section and the property. Do not catch this exception.

4. Create the configuration files in `src/<Root>.Api/`. (Item 4)

   | File | Content |
   |---|---|
   | `appsettings.json` | Every key with its default value, or an empty value when the key has no safe default. No secret. |
   | `appsettings.Development.json` | Local overrides, for example log level `Debug`. |
   | `appsettings.Staging.json` | Non-secret overrides only. |
   | `appsettings.Production.json` | Non-secret overrides only. |

   Read the environment name from `ASPNETCORE_ENVIRONMENT`.

   Fix these values, so that every run gives the same files:

   | Key | `appsettings.json` | `appsettings.Development.json` | `appsettings.Production.json` |
   |---|---|---|---|
   | `Authentication:Authority` | empty | `https://dev-issuer.local/` | not set: the deployment supplies it (environment variable `Authentication__Authority` or the secret store) |
   | `Authentication:Audience` | `<root-lowercase-hyphen>-api` | not set | not set |
   | `Documentation:Enabled` | `true` | not set | `false` |
   | `Secrets:SecretName` | empty | not set | `<root-lowercase-hyphen>/production` (example value) |
   | `Secrets:Region` | empty | not set | `eu-west-1` (example value) |

   Fix the values of the other settings in `appsettings.json` in the same way. Each pass that adds a section writes these values. The Development and Production files do not set them.

   | Key | Value | Written by |
   |---|---|---|
   | `Limits:MaxBodyBytes` | `1048576` | SPEC-003 |
   | `Limits:TimeoutSeconds` | `30` | SPEC-003 |
   | `RateLimit:Permits` | `100` | SPEC-003 |
   | `RateLimit:WindowSeconds` | `60` | SPEC-003 |
   | `Cors:AllowedOrigins` | `["https://app.example.com"]` | SPEC-003 |
   | `Worker:IntervalSeconds` | `60` | integration items (`B01`) |
   | `ExternalReference:BaseUrl` | `https://reference.example.com/` | integration items (`B03`) |
   | `ExternalReference:TimeoutSeconds` | `10` | integration items (`B03`) |
   | `ExternalReference:RetryCount` | `3`, range `1` to `5` (the resilience handler rejects `0`) | integration items (`B03`) |
   | `ExternalReference:ApiKey` | empty, `[Required]`, a secret: user secret, environment variable or secret store | integration items (`B03`) |

   `Documentation` and `Cors` are read through the options pattern like every other section (Step 3): `DocumentationSettings` and `CorsSettings` are bound with `AddOptions<T>()`, and the code that needs a value reads it from `IOptions<T>`. Read no configuration key directly with `configuration["..."]`, except the code that runs before the host is built (`AddDeployedSecrets`) and `OTEL_EXPORTER_OTLP_ENDPOINT` (SPEC-003 Step 20).

   The two `Secrets` values in the Production file are examples. Write them as given, and mark them as examples in the README configuration table. The team replaces them with its own secret name and region before the first deployment. The authority and the audience are not secrets. The empty `Authentication:Authority` in the base file stops a start outside Development until the deployment supplies it (Step 3, rule 3). The development authority is a placeholder: in Development no network call is made, and the token is validated against a local key with this value as the expected issuer.

5. Set up local secrets (`DEV02`). (Item 5)

   ```bash
   dotnet user-secrets init --project src/<Root>.Api
   dotnet user-secrets set "<Section>:<Key>" "<value>" --project src/<Root>.Api
   ```

   Create `.env.example` at the repository root with one line per secret key and a placeholder value. Confirm that `.gitignore` lists `.env`.

   ```text
   POSTGRES_PASSWORD=<change-me>
   Authentication__Authority=<change-me>
   ```

   Use a double underscore in `.env` keys to express the section separator.

   Say in the README, in the "Run locally" section, how a setting reaches the service:

   | Where the service runs | Secret value | Non-secret value |
   |---|---|---|
   | `dotnet run` (Development) | user secrets (`dotnet user-secrets set`) | `appsettings.Development.json` |
   | `docker compose` | `.env` (read only by `docker compose`) | `docker-compose.yml` |
   | deployed environment | the secret store (Step 6) or an environment variable | `appsettings.<Environment>.json` |

   `dotnet run` does not read `.env`. A key that has no default and is not in a file of this table stops the start with the message of Step 3.

6. Load secrets in deployed environments (`SEC03`). Add the loading code only. Do not create the store. (Item 6)

   1. Add the package to the Infrastructure project. The version is in `Directory.Packages.props` (SPEC-001 Step 6).

      ```xml
      <PackageReference Include="Kralizek.Extensions.Configuration.AWSSecretsManager" />
      ```

   2. Add a settings class `SecretsSettings` in `src/<Root>.Api/Settings/SecretsSettings.cs`. Section `Secrets`, with the string keys `SecretName` and `Region`. Both are empty in `appsettings.json`. Do not mark them `required`: Development leaves them empty. Put `[RegularExpression]` attributes on them with the patterns of the table in the next item. An empty value passes a `[RegularExpression]`.
   3. Add the validation rule. Check it in `AddDeployedSecrets` (item 5) before the store is added. It applies outside Development only.

      | Key | Rule | When it fails |
      |---|---|---|
      | `Secrets:SecretName` | Empty means no secret store is configured: skip the store. Otherwise it matches `^[A-Za-z0-9/_+=.@-]{1,512}$`. | Stop startup with a message that names the key. |
      | `Secrets:Region` | Required when `SecretName` is not empty. It matches `^[a-z]{2}(-[a-z]+)+-[0-9]$`, for example `eu-west-1`. | Stop startup with a message that names the key. |

   4. Add the extension method in `src/<Root>.Infrastructure/Secrets/SecretStoreExtensions.cs`. The cloud SDK stays in Infrastructure. The secret holds a JSON object whose keys are configuration keys, for example `Database:ConnectionString`.

      ```csharp
      using Kralizek.Extensions.Configuration;

      public static IConfigurationBuilder AddSecretStore(this IConfigurationBuilder builder, string secretName, string region)
      {
          ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
          ArgumentException.ThrowIfNullOrWhiteSpace(region);
          if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AWS_REGION")))
          {
              Environment.SetEnvironmentVariable("AWS_REGION", region);
          }
          return builder.AddSecretsManagerKnownSecret(secretName);
      }
      ```

   5. Write the extension method `AddDeployedSecrets` in `src/<Root>.Api/Secrets/DeployedSecretsExtensions.cs`. `Program.cs` calls it first (item 2). It adds the store only when the environment is not Development.

      ```csharp
      public static WebApplicationBuilder AddDeployedSecrets(this WebApplicationBuilder builder)
      {
          if (builder.Environment.IsDevelopment())
          {
              return builder;
          }

          var secrets = builder.Configuration.GetSection(SecretsSettings.SectionName).Get<SecretsSettings>();
          if (secrets is not null && !string.IsNullOrWhiteSpace(secrets.SecretName))
          {
              Validator.ValidateObject(secrets, new ValidationContext(secrets), validateAllProperties: true);
              if (string.IsNullOrWhiteSpace(secrets.Region))
              {
                  throw new InvalidOperationException("Secrets:Region is required when Secrets:SecretName is set.");
              }
              builder.Configuration.AddSecretStore(secrets.SecretName, secrets.Region);
          }
          return builder;
      }
      ```

   A Production file that names the secret (`Secrets:SecretName` with a value) makes a Production start call the cloud. To start Production on a developer machine, override the secret name with an empty value on the command line. Do not use an empty environment variable such as `Secrets__SecretName=`: Windows drops an empty environment variable, so the file value stays.

   ```bash
   dotnet run --project src/<Root>.Api --no-launch-profile -- --environment Production --Secrets:SecretName=
   ```

   This code is for `SEC03 = "AWS Secrets Manager"`. For another `SEC03` answer, ask the user for the matching configuration provider package.

7. Add the liveness endpoint in its final form. It tests the process only and has no dependency. Create it once. SPEC-003 does not change it and only adds the readiness endpoint beside it. (Item 7)

   ```csharp
   // in AddApi
   services.AddHealthChecks();

   // in UseApi
   app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
      .AllowAnonymous();
   ```

8. Write the startup log line (item 8). Use the framework logger. Log the application name, the version and the environment name once, after `Build()`. Use a source-generated log method. A direct `LogInformation(...)` call with computed arguments fails the build under the analyzer level `latest-recommended` (CA1873). Put the method in `src/<Root>.Api/Logging/StartupLog.cs`, together with the extension method `LogStartup` that `Program.cs` calls (item 2).

   ```csharp
   // src/<Root>.Api/Logging/StartupLog.cs
   internal static partial class StartupLog
   {
       public static void LogStartup(this WebApplication app)
       {
           var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
           Starting(app.Logger, "<Root>.Api", version, app.Environment.EnvironmentName);
       }

       [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Application} {Version} in {Environment}")]
       private static partial void Starting(ILogger logger, string application, string version, string environment);
   }
   ```

   Use this form for every log call whose arguments are computed.

9. Write the README (item 9). This is the only README content list. Write every section in the table that the SPEC-002 column marks. Later passes add rows only where the table says so. Never keep a second list in another file. (Item 9)

   | Section | Content | Written by |
   |---|---|---|
   | Prerequisites | SDK version from `global.json`, and Docker when a later pass needs it | SPEC-001 |
   | Run locally | `dotnet run --project src/<Root>.Api` and the URL from the `http` profile in `Properties/launchSettings.json` | SPEC-001 |
   | Tests | `dotnet test` | SPEC-001 |
   | Configuration | One row per settings key: key, purpose, required, default | SPEC-002, updated by each later pass that adds a key |
   | Project structure | The tree of the repository | SPEC-001, updated by each later pass |
   | Naming conventions | Files, classes, endpoints and database tables (CB-02) | SPEC-002 |
   | Sample log line | One JSON log line with all eight fields (OBS-03) | SPEC-003 |
   | Reference pattern | Names the sample resource as the reference pattern and lists the steps to add the next feature (SPEC-005 item 13) | SPEC-005 |

   SPEC-006 only checks that the README has every section and that the steps work. Write each section once, in the pass the last column names, and change a section later only when that column says "updated". Do not write the README as one piece at the end and do not rewrite a section a pass has written.

## Checks

Run these from the repository root. Each must pass.

1. Run `dotnet build`. It finishes with 0 warnings and 0 errors (CB-07).
2. Run `dotnet format --verify-no-changes`. It passes (CB-06).
3. Run `dotnet run --project src/<Root>.Api --launch-profile http`. It starts and listens on the `applicationUrl` of the `http` profile in `Properties/launchSettings.json` (the SDK 10 template uses `http://localhost:5033`). Read the URL from that file. A request to `<url>/health/live` returns 200 (OBS-04, liveness part).

   ```bash
   curl -s -o /dev/null -w "%{http_code}" http://localhost:5033/health/live
   ```

4. Remove one required setting and start the service. It stops with a message that names the key (CB-04).
5. Read `Program.cs`. It holds only the registration and pipeline calls of Step 2 and registers no individual service (CB-03).
6. Read `<Root>.Domain.csproj`. It has no `PackageReference` and no project reference (CB-02).
7. Compare the README configuration table with the settings classes. Every key has one row. Compare `.env.example` with the secret keys. Every key has one placeholder.

## Done when

All items in the "Done when" list of the language-neutral spec pass.
