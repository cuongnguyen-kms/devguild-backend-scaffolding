# File Map: C# / ASP.NET Core

This file lists every file of the baseline project. It fixes the path and name of each file, so that repeated runs give the same file tree. Read it with `profile.md`, before SPEC-001.

## Rules

1. Create no file that this map does not list, except build output (`bin/`, `obj/`, `TestResults/`, `coverage/`, `.tools/`).
2. Use the exact path and file name in the "Path" column. Do not rename a file, do not move it to another folder, and do not add a folder.
3. Each type lives in its own file, named after the type. The files that hold more than one type are listed in "Files that group types". The map groups types on purpose in these files only.
4. A row marked "conditional" exists only when its condition holds. Create it in the pass named in the "Pass" column.
5. A spec that gives a path or a type name must agree with this map. When they differ, this map wins and the spec is wrong: use the map and record the difference.
6. `<Pass>` is the pass (SPEC-nnn) that creates the file. A later pass changes the content of a file but never its path.

## Placeholders

| Name | Source | Worked example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<root-lowercase-hyphen>` | `<Root>` in lowercase, dots replaced by hyphens | `acme-orders` |
| `<Module>` | first module in `A02`, singular PascalCase | `Product` |
| `<Modules>` | the same module, plural PascalCase (the folder name) | `Products` |
| `<modules>` | `<Modules>` in kebab-case | `products` |
| `<timestamp>` | the 14-digit time that `dotnet ef` writes | `20261202174413` |

The worked example is `Acme.Orders` with `A02 = "products"`. For it, `src/<Root>.Domain/<Modules>/<Module>.cs` is `src/Acme.Orders.Domain/Products/Product.cs`.

## Files that group types

These files hold more than one type on purpose. Every other file holds one type.

| File | Types in it |
|---|---|
| `src/<Root>.Application/Common/Abstractions.cs` | `ICurrentUser`, `ICorrelationContext`, `IUnitOfWork`, `IDataSeeder` |
| `src/<Root>.Application/Common/Exceptions.cs` | `NotFoundException`, `ConflictException`, `PreconditionFailedException`, `ExternalServiceException` |
| `src/<Root>.Application/Common/Paging.cs` | `PagedQuery`, `IPagedResult`, `PagedResult<T>` |
| `src/<Root>.Application/Common/IdempotencyContracts.cs` | `IIdempotencyStore`, `IdempotencyRecord` (conditional) |
| `src/<Root>.Application/<Modules>/<Module>Contracts.cs` | `Create<Module>Request`, `Update<Module>Request`, `<Module>Response`, `List<Modules>Request`, `<Module>SortFields` |
| `src/<Root>.Application/<Modules>/<Module>Validators.cs` | `Create<Module>RequestValidator`, `Update<Module>RequestValidator`, `List<Modules>RequestValidator` |
| `src/<Root>.Api/ApiPipeline.cs` | the static class `ApiPipeline` with the two methods `UseApi` and `MapApi` |
| `src/<Root>.Api/Logging/StartupLog.cs` | the static class `StartupLog` with the generated log method and `LogStartup` |
| `src/<Root>.Api/Seeding/SeedingExtensions.cs` | the static class `SeedingExtensions` with `SeedDevelopmentDataAsync` and its generated log method |

A test double (a fake or a stub of an interface) is a private nested class in the one test file that uses it, and is not listed here. Unit tests use NSubstitute where a substitute is enough. The only shared test-support types are the files in `Support/`.

A migration file holds the migration class. Its `.Designer.cs` file holds the generated model part of the same class. Both are written by `dotnet ef`.

## Root files

| Path | Pass | Purpose |
|---|---|---|
| `<Root>.slnx` | SPEC-001 | Solution file (`<Root>.sln` with an SDK older than 10) |
| `global.json` | SPEC-001 | Pins the SDK |
| `Directory.Build.props` | SPEC-001 | Shared build properties |
| `Directory.Packages.props` | SPEC-001 | Central package versions |
| `.editorconfig` | SPEC-001 | Formatter, naming and analyzer rules |
| `.gitattributes` | SPEC-001 | Forces LF line endings in the repository |
| `.gitignore` | SPEC-001 | Ignore list (from `dotnet new gitignore`, with `.env`, `.tools/`, `TestResults/`, `coverage/` added) |
| `.env.example` | SPEC-001 | One placeholder per secret key for `docker compose` |
| `dotnet-tools.json` | SPEC-004 | Pins `dotnet-ef` |
| `README.md` | SPEC-001 | The only README (sections in SPEC-002 Step 9) |
| `docker-compose.yml` | SPEC-004 | Local database |
| `Dockerfile` | SPEC-006 | Multi-stage container build |
| `.dockerignore` | SPEC-006 | Files kept out of the image |
| `coverlet.runsettings` | SPEC-006 | Coverage settings that exclude migrations |
| `openapi.yaml` | SPEC-003, conditional (`API09` is contract-first) | The contract |

## `.github/`

| Path | Pass | Purpose |
|---|---|---|
| `.github/workflows/ci.yml` | SPEC-006 | CI pipeline (the format of another CI system replaces it when the user chose one) |
| `.github/dependabot.yml` | SPEC-006 | Weekly dependency updates for `nuget` and `docker` |

## `docs/`

| Path | Pass | Purpose |
|---|---|---|
| `docs/choices.md` | entry guide (Workflow step 1) | The effective answer for every choice |
| `docs/architecture.md` | SPEC-006 | Layers diagram and links to the decision records |
| `docs/compliance-report.md` | SPEC-006 | The compliance report |
| `docs/operations.md` | SPEC-006, conditional (`P03` is not "Prototype / proof of concept") | Rollout, backup and alerts |

## `docs/decisions/`

The names are fixed. Write one record each, in this order.

| Path | Pass | Purpose |
|---|---|---|
| `docs/decisions/adr-001-clean-architecture.md` | SPEC-006 | Layering (`A01`) |
| `docs/decisions/adr-002-single-solution-layout.md` | SPEC-006 | One solution with `src/` and `tests/` |
| `docs/decisions/adr-003-postgresql-with-ef-core.md` | SPEC-006 | Database and ORM (`D01`, `D02`) |
| `docs/decisions/adr-004-jwt-bearer-and-permission-policies.md` | SPEC-006 | Authentication and authorization (`I01`, `I02`) |
| `docs/decisions/adr-005-envelope-and-problem-details.md` | SPEC-006 | Response format and error format (`API03`, `API04`) |

## `src/<Root>.Domain`

| Path | Pass | Purpose |
|---|---|---|
| `src/<Root>.Domain/<Root>.Domain.csproj` | SPEC-001 | Project file (no package, no project reference) |
| `src/<Root>.Domain/packages.lock.json` | SPEC-001 | Lock file |
| `src/<Root>.Domain/Common/BaseEntity.cs` | SPEC-004 | Base entity: ID, audit columns, row version |
| `src/<Root>.Domain/Common/DomainException.cs` | SPEC-003 | Business rule violation (400) |
| `src/<Root>.Domain/<Modules>/<Module>.cs` | SPEC-005 | Sample entity |

## `src/<Root>.Application`

| Path | Pass | Purpose |
|---|---|---|
| `src/<Root>.Application/<Root>.Application.csproj` | SPEC-001 | Project file |
| `src/<Root>.Application/packages.lock.json` | SPEC-001 | Lock file |
| `src/<Root>.Application/DependencyInjection.cs` | SPEC-001 (placeholder), SPEC-002 | `AddApplication` |
| `src/<Root>.Application/ApplicationAssemblyMarker.cs` | SPEC-003 | Marker type for validator scanning |
| `src/<Root>.Application/Common/Abstractions.cs` | SPEC-003 | Small shared interfaces (see "Files that group types") |
| `src/<Root>.Application/Common/IRepository.cs` | SPEC-004 | `IRepository<T>` |
| `src/<Root>.Application/Common/Exceptions.cs` | SPEC-003 | Application exceptions |
| `src/<Root>.Application/Common/Paging.cs` | SPEC-003 | Paging types |
| `src/<Root>.Application/Common/Permissions.cs` | SPEC-003 | Static class `Permissions` with the permission names |
| `src/<Root>.Application/Common/DevelopmentUsers.cs` | SPEC-004 | `DevelopmentUsers.SeedOwnerId` |
| `src/<Root>.Application/Common/IExternalReferenceClient.cs` | integration items (`B03`) | Interface of the sample external client |
| `src/<Root>.Application/Common/IWorkerJob.cs` | integration items (`B01`) | Interface of the sample job |
| `src/<Root>.Application/Common/IdempotencyContracts.cs` | SPEC-003, conditional (`API07.IDEM = "Yes"`) | Idempotency store interface and record |
| `src/<Root>.Application/Common/IAuditWriter.cs` | SPEC-003, conditional (`SEC04 = "Yes"`) | Audit writer interface |
| `src/<Root>.Application/Common/ITenantAccessor.cs` | SPEC-003, conditional (`I04` is not "No") | Tenant accessor interface |
| `src/<Root>.Application/<Modules>/<Module>Contracts.cs` | SPEC-005 | Requests and response |
| `src/<Root>.Application/<Modules>/<Module>Validators.cs` | SPEC-005 | Validators |
| `src/<Root>.Application/<Modules>/<Module>Mapper.cs` | SPEC-005 | `<Module>Mapper` (Mapperly) |
| `src/<Root>.Application/<Modules>/I<Module>Repository.cs` | SPEC-005 | Repository interface |
| `src/<Root>.Application/<Modules>/I<Module>Service.cs` | SPEC-005 | Service interface |
| `src/<Root>.Application/<Modules>/<Module>Service.cs` | SPEC-005 | Service |

## `src/<Root>.Infrastructure`

| Path | Pass | Purpose |
|---|---|---|
| `src/<Root>.Infrastructure/<Root>.Infrastructure.csproj` | SPEC-001 | Project file (with `InternalsVisibleTo`) |
| `src/<Root>.Infrastructure/packages.lock.json` | SPEC-001 | Lock file |
| `src/<Root>.Infrastructure/DependencyInjection.cs` | SPEC-001 (placeholder), SPEC-002 | `AddInfrastructure` |
| `src/<Root>.Infrastructure/Secrets/SecretStoreExtensions.cs` | SPEC-002 | `AddSecretStore` |
| `src/<Root>.Infrastructure/Settings/DatabaseSettings.cs` | SPEC-004 | Database settings |
| `src/<Root>.Infrastructure/Settings/WorkerSettings.cs` | integration items (`B01`) | Worker settings |
| `src/<Root>.Infrastructure/Settings/ExternalReferenceSettings.cs` | integration items (`B03`) | External client settings |
| `src/<Root>.Infrastructure/Persistence/AppDbContext.cs` | SPEC-004 | Database context and unit of work |
| `src/<Root>.Infrastructure/Persistence/BaseEntityMapping.cs` | SPEC-004 | Maps the base entity columns |
| `src/<Root>.Infrastructure/Persistence/EfRepository.cs` | SPEC-004 | `EfRepository<T>` |
| `src/<Root>.Infrastructure/Seeding/DevelopmentDataSeeder.cs` | SPEC-004 | `DevelopmentDataSeeder` |
| `src/<Root>.Infrastructure/<Modules>/<Module>Configuration.cs` | SPEC-005 | Entity configuration |
| `src/<Root>.Infrastructure/<Modules>/<Module>Repository.cs` | SPEC-005 | Repository |
| `src/<Root>.Infrastructure/Idempotency/EfIdempotencyStore.cs` | SPEC-004, conditional (`API07.IDEM = "Yes"`) | Idempotency store |
| `src/<Root>.Infrastructure/Idempotency/IdempotencyRecordEntity.cs` | SPEC-004, conditional | Idempotency record entity |
| `src/<Root>.Infrastructure/Idempotency/IdempotencyRecordConfiguration.cs` | SPEC-004, conditional | Its configuration |
| `src/<Root>.Infrastructure/Audit/AuditEventEntity.cs` | SPEC-004, conditional (`SEC04 = "Yes"`) | Audit row |
| `src/<Root>.Infrastructure/Audit/AuditEventConfiguration.cs` | SPEC-004, conditional | Its configuration |
| `src/<Root>.Infrastructure/Audit/EfAuditWriter.cs` | SPEC-004, conditional | Audit writer |
| `src/<Root>.Infrastructure/Workers/SampleJob.cs` | integration items (`B01`) | The sample job |
| `src/<Root>.Infrastructure/Workers/SampleJobWorker.cs` | integration items (`B01`) | The hosted service that runs it |
| `src/<Root>.Infrastructure/ExternalReference/ExternalReferenceClient.cs` | integration items (`B03`) | Typed client |
| `src/<Root>.Infrastructure/ExternalReference/CorrelationForwardingHandler.cs` | integration items (`B03`) | Forwards the correlation header |

### Migrations

The folder is `src/<Root>.Infrastructure/Migrations/`. `dotnet ef` writes these files in this order:

| Path | Pass | Purpose |
|---|---|---|
| `Migrations/<timestamp>_InitialCreate.cs` and `.Designer.cs` | SPEC-004 Step 10 | Base state with no sample table |
| `Migrations/<timestamp>_AddIdempotencyRecords.cs` and `.Designer.cs` | SPEC-004 Step 10, conditional (`API07.IDEM = "Yes"`) | Idempotency table |
| `Migrations/<timestamp>_Add<Module>.cs` and `.Designer.cs` | SPEC-004 Step 10 | Sample table (for the example, `<timestamp>_AddProduct.cs`) |
| `Migrations/AppDbContextModelSnapshot.cs` | SPEC-004 Step 10 | Model snapshot |

The timestamp comes from the clock, so it differs from run to run. Compare a migration name without its timestamp (unit check T5 ignores it). The migration names above are fixed.

## `src/<Root>.Api`

| Path | Pass | Purpose |
|---|---|---|
| `src/<Root>.Api/<Root>.Api.csproj` | SPEC-001 | Project file |
| `src/<Root>.Api/packages.lock.json` | SPEC-001 | Lock file |
| `src/<Root>.Api/Program.cs` | SPEC-001 | Composition root (registration and pipeline calls only) |
| `src/<Root>.Api/DependencyInjection.cs` | SPEC-001 (placeholder), SPEC-002 | `AddApi` |
| `src/<Root>.Api/ApiPipeline.cs` | SPEC-003 | `UseApi` and `MapApi` |
| `src/<Root>.Api/appsettings.json` | SPEC-002 | Defaults |
| `src/<Root>.Api/appsettings.Development.json` | SPEC-002 | Local overrides |
| `src/<Root>.Api/appsettings.Staging.json` | SPEC-002 | Non-secret overrides |
| `src/<Root>.Api/appsettings.Production.json` | SPEC-002 | Non-secret overrides |
| `src/<Root>.Api/Properties/launchSettings.json` | SPEC-001 | Launch profiles (from the template) |
| `src/<Root>.Api/Settings/AuthenticationSettings.cs` | SPEC-003 | Authority and audience |
| `src/<Root>.Api/Settings/LimitsSettings.cs` | SPEC-003 | Body size and timeout |
| `src/<Root>.Api/Settings/RateLimitSettings.cs` | SPEC-003 | Rate limit |
| `src/<Root>.Api/Settings/CorsSettings.cs` | SPEC-003 | Allowed origins |
| `src/<Root>.Api/Settings/DocumentationSettings.cs` | SPEC-003 | Documentation switch |
| `src/<Root>.Api/Settings/ShutdownSettings.cs` | SPEC-002 | Shutdown timeout |
| `src/<Root>.Api/Settings/SecretsSettings.cs` | SPEC-002 | Secret store name and region |
| `src/<Root>.Api/Secrets/DeployedSecretsExtensions.cs` | SPEC-002 | `AddDeployedSecrets(this WebApplicationBuilder)` |
| `src/<Root>.Api/Logging/LoggingExtensions.cs` | SPEC-003 | `AddApiLogging(this WebApplicationBuilder)` |
| `src/<Root>.Api/Logging/StartupLog.cs` | SPEC-002 | `LogStartup(this WebApplication)` |
| `src/<Root>.Api/Logging/JsonLogFormatter.cs` | SPEC-003 | JSON log formatter |
| `src/<Root>.Api/Logging/RequestContextEnricher.cs` | SPEC-003 | Adds `correlationId`, `traceId`, `userId` |
| `src/<Root>.Api/Logging/SensitiveDataDestructuringPolicy.cs` | SPEC-003 | Masks sensitive values |
| `src/<Root>.Api/Seeding/SeedingExtensions.cs` | SPEC-004 | `SeedDevelopmentDataAsync(this WebApplication)` |
| `src/<Root>.Api/Health/ReadinessWriter.cs` | SPEC-003 | Static class `ReadinessWriter`: `WriteReadinessAsync` and `IsInternal` |
| `src/<Root>.Api/Auth/DevTokenService.cs` | SPEC-003 | Development token service |
| `src/<Root>.Api/Auth/DevTokenRequest.cs` | SPEC-003 | Request of the token endpoint |
| `src/<Root>.Api/Auth/DevTokenEndpoints.cs` | SPEC-003 | `MapDevToken`, called by `MapApi` |
| `src/<Root>.Api/Http/CorrelationMiddleware.cs` | SPEC-003 | Correlation header |
| `src/<Root>.Api/Http/SecurityHeadersMiddleware.cs` | SPEC-003 | Security headers and body size check |
| `src/<Root>.Api/Http/RequestBufferingMiddleware.cs` | SPEC-003, conditional (`API07.IDEM = "Yes"`) | Enables request body buffering |
| `src/<Root>.Api/Http/GlobalExceptionHandler.cs` | SPEC-003 | Maps exceptions to `ProblemDetails` |
| `src/<Root>.Api/Http/ValidationFilter.cs` | SPEC-003 | `ValidationFilter<T>` |
| `src/<Root>.Api/Http/SuccessEnvelopeFilter.cs` | SPEC-003 | Envelope filter |
| `src/<Root>.Api/Http/EnvelopeResult.cs` | SPEC-003 | Result that writes the envelope |
| `src/<Root>.Api/Http/HttpCurrentUser.cs` | SPEC-004 | `ICurrentUser` from the `sub` claim |
| `src/<Root>.Api/Http/HttpCorrelationContext.cs` | SPEC-003 | `ICorrelationContext` from the request |
| `src/<Root>.Api/Http/IdempotentMetadata.cs` | SPEC-003, conditional (`API07.IDEM = "Yes"`) | Marker class |
| `src/<Root>.Api/Http/IdempotencyFilter.cs` | SPEC-003, conditional | Idempotency filter |
| `src/<Root>.Api/Http/StoredResponseResult.cs` | SPEC-003, conditional | Replays a stored response |
| `src/<Root>.Api/Http/DeprecationHeadersFilter.cs` | conditional (a version is deprecated) | Not part of the baseline |
| `src/<Root>.Api/<Modules>/<Modules>Endpoints.cs` | SPEC-005 | Endpoints (`Map<Modules>`) |

## `tests/<Root>.UnitTests`

| Path | Pass | Purpose |
|---|---|---|
| `tests/<Root>.UnitTests/<Root>.UnitTests.csproj` | SPEC-001 | Project file |
| `tests/<Root>.UnitTests/packages.lock.json` | SPEC-001 | Lock file |
| `tests/<Root>.UnitTests/<Modules>/<Module>ServiceTests.cs` | SPEC-005 | Service tests |
| `tests/<Root>.UnitTests/<Modules>/<Module>ValidatorTests.cs` | SPEC-005 | Validator tests |
| `tests/<Root>.UnitTests/Architecture/ArchitectureTests.cs` | SPEC-006, conditional (`T04.ARCH = "Yes"`) | Dependency direction tests |

## `tests/<Root>.IntegrationTests`

| Path | Pass | Purpose |
|---|---|---|
| `tests/<Root>.IntegrationTests/<Root>.IntegrationTests.csproj` | SPEC-001 | Project file |
| `tests/<Root>.IntegrationTests/packages.lock.json` | SPEC-001 | Lock file |
| `tests/<Root>.IntegrationTests/AssemblyInfo.cs` | SPEC-001 | Disables test parallelization |
| `tests/<Root>.IntegrationTests/Support/LogCapture.cs` | SPEC-003 | The one shared in-memory log sink that the log-capturing tests read (`LogCapture`, a static class with the `ILogEventSink` and the captured events); it is written in SPEC-005 Step 12 with `ApiFactory` |
| `tests/<Root>.IntegrationTests/Support/ApiFactory.cs` | SPEC-005 | Base factory (no database) |
| `tests/<Root>.IntegrationTests/Support/PostgresApiFactory.cs` | SPEC-005 | Factory with the PostgreSQL container |
| `tests/<Root>.IntegrationTests/Support/Docker.cs` | SPEC-005 | `Docker.IsAvailable` |
| `tests/<Root>.IntegrationTests/Support/DockerFactAttribute.cs` | SPEC-005 | `[DockerFact]` |
| `tests/<Root>.IntegrationTests/Support/TestClient.cs` | SPEC-005 | Creates a client with a development token |
| `tests/<Root>.IntegrationTests/Support/FakeExternalReferenceClient.cs` | integration items (`B03`) | Test double of the external client |
| `tests/<Root>.IntegrationTests/PipelineTests.cs` | SPEC-003 | Correlation, errors, headers, limits, CORS, versioning |
| `tests/<Root>.IntegrationTests/AuthenticationTests.cs` | SPEC-003 | 401 and 403 cases |
| `tests/<Root>.IntegrationTests/HealthTests.cs` | SPEC-003, SPEC-004 | Liveness and readiness |
| `tests/<Root>.IntegrationTests/OpenApiTests.cs` | SPEC-003 | Document and Swagger UI |
| `tests/<Root>.IntegrationTests/LoggingTests.cs` | SPEC-003 | Log fields and masking |
| `tests/<Root>.IntegrationTests/MigrationsTests.cs` | SPEC-004 | `Migrations_apply_to_an_empty_database` |
| `tests/<Root>.IntegrationTests/<Modules>/<Module>EndpointTests.cs` | SPEC-005 | CRUD, 400, 404, 409, 412 and paging |
| `tests/<Root>.IntegrationTests/IdempotencyTests.cs` | SPEC-005, conditional (`API07.IDEM = "Yes"`) | Idempotency |
| `tests/<Root>.IntegrationTests/WorkerTests.cs` | integration items (`B01`) | Worker runs the job and stops |
| `tests/<Root>.IntegrationTests/ExternalReferenceClientTests.cs` | integration items (`B03`) | Client with the resilience handler |
