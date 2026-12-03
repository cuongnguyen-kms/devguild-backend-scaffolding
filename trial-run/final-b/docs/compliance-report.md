# Compliance Report

Project: `Acme.Orders`
Date: `2026-12-03`
Applicable items: `51`

Environment of the checks: Windows, PowerShell, .NET SDK 10.0.404. No container runtime (Docker) is installed and no CI system is available. A check that names CI is recorded as a local run (`checklist/index.md`, "When a check cannot run as written", item 1). A check that needs PostgreSQL or a container is `Not done` with the reason (item 2). The integration tests that need PostgreSQL are written and are skipped with the reason `Docker is not available`. A test over a stub is not used as evidence for an item that needs a real service (item 4).

Last full run: unit tests 24 passed, 0 failed, 0 skipped. Integration tests 51 passed, 0 failed, 18 skipped (Docker). Build: 0 warnings, 0 errors. Format check passes. Line coverage 53.9% (the skipped tests lower it).

| ID | Result | Files | Tests |
|---|---|---|---|
| CB-01 | Done | README.md; global.json; Acme.Orders.slnx | fresh clone (`git clone`) restored with `--locked-mode`, built and ran 75 tests; the API started from the clone with `dotnet run --project src/Acme.Orders.Api --launch-profile http` and `/health/live` returned 200 (the connection string came from the environment variable `Database__ConnectionString` instead of a user secret) |
| CB-02 | Done | README.md (Project structure, Naming conventions); src/Acme.Orders.Domain/Acme.Orders.Domain.csproj | README tree compared with the repository; Domain project has no PackageReference and no ProjectReference |
| CB-03 | Done | src/Acme.Orders.Api/Program.cs; src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Application/DependencyInjection.cs; src/Acme.Orders.Infrastructure/DependencyInjection.cs | read Program.cs: calls to the three entry points and the extension methods only |
| CB-04 | Done | src/Acme.Orders.Api/Settings/; src/Acme.Orders.Infrastructure/Settings/; src/Acme.Orders.Api/appsettings.json | started without `Database:ConnectionString`: stopped with `The ConnectionString field is required` (OptionsValidationException) |
| CB-05 | Done | .gitignore; .env.example | `.gitignore` lists `.env`; `gitleaks detect --source .` reported no leaks |
| CB-06 | Done | .editorconfig; .github/workflows/ci.yml | local run: `dotnet format --verify-no-changes` passes (exit 0); an unformatted change in a clone failed it (exit 2). The pipeline file holds the step |
| CB-07 | Done | Directory.Build.props; .editorconfig | `dotnet build` reports 0 warnings and 0 errors |
| CB-08 | Done | Directory.Packages.props; src/*/packages.lock.json; tests/*/packages.lock.json | no `Version=` in any project file; `dotnet restore --locked-mode` passes in a fresh clone |
| API-01 | Not done: the five operations are covered by integration tests that need PostgreSQL and a container runtime, and the machine has no Docker | src/Acme.Orders.Api/Products/ProductsEndpoints.cs; src/Acme.Orders.Application/Products/; src/Acme.Orders.Infrastructure/Products/; src/Acme.Orders.Domain/Products/Product.cs | tests/Acme.Orders.IntegrationTests/Products/ProductEndpointTests.cs (written, skipped: Docker is not available); unit tests of the service pass |
| API-02 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/Products/ProductsEndpoints.cs | PipelineTests.Versioned_response_reports_supported_versions (the v1 path is reached and the response has `api-supported-versions`) |
| API-03 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/ApiPipeline.cs | OpenApiTests: document lists the five operations, declares the Bearer scheme and 401/404 responses; `/swagger/index.js` contains `/openapi/v1.json`; documentation is off when `Documentation:Enabled` is false |
| API-04 | Done | src/Acme.Orders.Application/Products/ProductValidators.cs; src/Acme.Orders.Api/Http/ValidationFilter.cs | PipelineTests.Validation_failure_returns_400_with_field_errors; ProductEndpointTests.Create_with_an_invalid_body_returns_400_with_an_error_for_the_failing_field (`errors.name`); ProductValidatorTests |
| API-05 | Not done: a success response needs a database (the five operations read or write a table) | src/Acme.Orders.Api/Http/SuccessEnvelopeFilter.cs; src/Acme.Orders.Api/Http/EnvelopeResult.cs | ProductEndpointTests (written, skipped: Docker is not available) |
| API-06 | Not done: the 409 and 412 cases need a database; the other statuses are covered | src/Acme.Orders.Api/Http/GlobalExceptionHandler.cs; src/Acme.Orders.Api/DependencyInjection.cs | PipelineTests and AuthenticationTests assert the same shape for 400, 401, 403, 404, 405, 413, 415, 429 and 500; 409 and 412 tests are in ProductEndpointTests (skipped) |
| API-07 | Done | src/Acme.Orders.Api/Http/GlobalExceptionHandler.cs | PipelineTests.Unexpected_exception_returns_a_safe_500_and_writes_one_error_log_entry |
| API-08 | Done | src/Acme.Orders.Application/Products/ProductMapper.cs; src/Acme.Orders.Application/Products/ProductContracts.cs | OpenApiTests.Document_holds_no_entity_schema |
| API-09 | Done | src/Acme.Orders.Application/Products/ProductValidators.cs; src/Acme.Orders.Infrastructure/Products/ProductRepository.cs | ProductEndpointTests.List_with_a_page_size_above_100_returns_400; ProductEndpointTests.List_with_an_unknown_sort_field_returns_400; ProductValidatorTests |
| API-10 | Not done: the idempotency store is a database table | src/Acme.Orders.Api/Http/IdempotencyFilter.cs; src/Acme.Orders.Api/Http/RequestBufferingMiddleware.cs; src/Acme.Orders.Infrastructure/Idempotency/ | tests/Acme.Orders.IntegrationTests/IdempotencyTests.cs (replay, mismatched body, concurrent duplicate; written, skipped: Docker is not available) |
| API-11 | Done | src/Acme.Orders.Api/DependencyInjection.cs | PipelineTests.Request_over_the_rate_limit_returns_429_with_retry_after; PipelineTests.Health_endpoints_are_never_rate_limited |
| API-12 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/Settings/CorsSettings.cs | PipelineTests.Request_from_an_unlisted_origin_gets_no_cors_headers; PipelineTests.Request_from_a_listed_origin_gets_cors_headers |
| API-13 | Done | src/Acme.Orders.Api/Http/SecurityHeadersMiddleware.cs; src/Acme.Orders.Api/ApiPipeline.cs | PipelineTests.Oversized_body_returns_413_problem_details; PipelineTests.Authenticated_response_carries_security_headers. The HTTPS redirect and HSTS run outside Development and are not covered by a test |
| API-14 | Done | src/Acme.Orders.Api/Products/ProductsEndpoints.cs | OpenApiTests.Paths_are_plural_kebab_case_nouns_without_verbs |
| API-15 | Not done: the status codes and the Location header of the five operations need a database | src/Acme.Orders.Api/Products/ProductsEndpoints.cs | ProductEndpointTests (written, skipped: Docker is not available) |
| SEC-01 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/Auth/ | AuthenticationTests: no token, expired token, wrong audience and garbage token return 401 |
| SEC-02 | Not done: the 404 for another user's resource needs a database; the 403 case passes | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Application/Common/Permissions.cs; src/Acme.Orders.Application/Products/ProductService.cs | AuthenticationTests.Missing_permission_returns_403_problem_details; ProductServiceTests (not found for another user); ProductEndpointTests.Another_users_product_returns_404 (skipped) |
| SEC-04 | Not done: the image cannot be built or scanned without a container runtime; the repository scan is clean | src/Acme.Orders.Api/Secrets/DeployedSecretsExtensions.cs; src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs; src/Acme.Orders.Api/appsettings.Production.json; Dockerfile | `gitleaks detect --source .` found no leaks; appsettings.Staging.json and appsettings.Production.json hold no secret value |
| SEC-05 | Done | src/Acme.Orders.Api/Logging/SensitiveDataDestructuringPolicy.cs | LoggingTests.Logged_object_with_an_email_address_shows_a_mask |
| SEC-08 | Done | .github/workflows/ci.yml; .github/dependabot.yml | local run: `dotnet list package --vulnerable --include-transitive` (no vulnerable package); local run: `gitleaks detect --source .` (no leaks). The pipeline file holds both steps |
| DAT-01 | Done | src/Acme.Orders.Application/Common/IRepository.cs; src/Acme.Orders.Infrastructure/Persistence/EfRepository.cs; src/Acme.Orders.Application/Common/Abstractions.cs | ProductServiceTests replace the repository with an NSubstitute double; ProductRepository derives from EfRepository<T> |
| DAT-02 | Done | src/Acme.Orders.Infrastructure/DependencyInjection.cs; src/Acme.Orders.Infrastructure/Settings/DatabaseSettings.cs | search for `Npgsql` finds it only in Infrastructure |
| DAT-03 | Not done: applying migrations needs PostgreSQL | src/Acme.Orders.Infrastructure/Migrations/ | tests/Acme.Orders.IntegrationTests/MigrationsTests.cs (written, skipped: Docker is not available); `dotnet ef migrations has-pending-model-changes` reports none |
| DAT-04 | Not done: a stale update and the audit fields need a database | src/Acme.Orders.Domain/Common/BaseEntity.cs; src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs | ProductEndpointTests.Stale_update_returns_409; ProductEndpointTests.Update_returns_200_and_sets_the_audit_fields (written, skipped) |
| DAT-05 | Not done: the unique constraint is checked by a database | src/Acme.Orders.Infrastructure/Products/ProductConfiguration.cs; src/Acme.Orders.Infrastructure/Migrations/ | ProductEndpointTests.Duplicate_sku_returns_409_from_the_unique_constraint (written, skipped); the migration holds `IX_products_sku` (unique) |
| DAT-06 | Not done: the seeder writes to a database | src/Acme.Orders.Infrastructure/Seeding/DevelopmentDataSeeder.cs; src/Acme.Orders.Api/Seeding/SeedingExtensions.cs | ProductEndpointTests.Seeder_run_twice_leaves_the_rows_unchanged (written, skipped) |
| INT-01 | Done | src/Acme.Orders.Infrastructure/Workers/SampleJobWorker.cs; src/Acme.Orders.Infrastructure/Workers/SampleJob.cs; src/Acme.Orders.Application/Common/IWorkerJob.cs; src/Acme.Orders.Infrastructure/Settings/WorkerSettings.cs | WorkerTests.Worker_runs_the_job_logs_the_run_and_stops_within_the_shutdown_timeout (the real worker; the sample job needs a database, so the test replaces the job with a counting double) |
| INT-03 | Done | src/Acme.Orders.Infrastructure/ExternalReference/; src/Acme.Orders.Application/Common/IExternalReferenceClient.cs; src/Acme.Orders.Infrastructure/Settings/ExternalReferenceSettings.cs | ExternalReferenceClientTests: success with correlation forwarding, provider error, server error with one retry, timeout (fake server in place of the provider) |
| INT-08 | Done | src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs; src/Acme.Orders.Application/Acme.Orders.Application.csproj | the Application project has no cloud SDK reference; Development reads no cloud service (the secret store is read outside Development only), so the emulator part is satisfied |
| OBS-01 | Done | src/Acme.Orders.Api/Logging/LoggingExtensions.cs | search of src finds no `Console.Write` and no direct `Serilog.Log` call |
| OBS-02 | Done | src/Acme.Orders.Api/Http/CorrelationMiddleware.cs; src/Acme.Orders.Api/Http/HttpCorrelationContext.cs; src/Acme.Orders.Infrastructure/ExternalReference/CorrelationForwardingHandler.cs | LoggingTests.Correlation_id_from_the_request_is_in_the_response_header_and_in_the_log_entries |
| OBS-03 | Done | src/Acme.Orders.Api/Logging/JsonLogFormatter.cs; README.md (Sample log line) | LoggingTests.Json_formatter_writes_the_eight_standard_fields (the README line is its output) |
| OBS-04 | Done | src/Acme.Orders.Api/ApiPipeline.cs; src/Acme.Orders.Api/Health/ReadinessWriter.cs | HealthTests.Readiness_returns_503_when_the_database_is_down_and_liveness_stays_200; HealthTests.Only_loopback_and_private_addresses_are_internal |
| OBS-05 | Not done: a trace with database spans needs a database | src/Acme.Orders.Api/DependencyInjection.cs | none: the HTTP instrumentation and `AddEntityFrameworkCoreInstrumentation` are configured, no trace was inspected |
| OBS-06 | Done | .editorconfig; src/Acme.Orders.Api/Settings/ShutdownSettings.cs; src/Acme.Orders.Api/DependencyInjection.cs | in a clone, an async call without the cancellation token failed the build with CA2016 |
| TST-01 | Done | tests/Acme.Orders.UnitTests/Products/ProductServiceTests.cs; tests/Acme.Orders.UnitTests/Products/ProductValidatorTests.cs | `dotnet test tests/Acme.Orders.UnitTests`: 24 passed |
| TST-02 | Done | coverlet.runsettings; .github/workflows/ci.yml | local run: `dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults` and ReportGenerator wrote `coverage/` (line coverage 53.9%; the 18 skipped tests lower it). The pipeline uploads `TestResults` |
| TST-03 | Not done: 18 integration tests need a PostgreSQL container and were skipped; the other 51 pass | tests/Acme.Orders.IntegrationTests/ | `dotnet test tests/Acme.Orders.IntegrationTests`: 51 passed, 18 skipped (Docker is not available) |
| TST-04 | Not done: the 404 case for another user's resource needs a database; the 401 and 403 cases pass | tests/Acme.Orders.IntegrationTests/Products/ProductEndpointTests.cs; tests/Acme.Orders.IntegrationTests/AuthenticationTests.cs | ProductEndpointTests.Requests_without_a_token_return_401_for_every_operation; ProductEndpointTests.Requests_without_the_permission_return_403_for_every_operation; ProductEndpointTests.Another_users_product_returns_404 (skipped) |
| DEL-01 | Not done: `docker compose up -d` and the database steps of the README could not run (no Docker) | README.md; docker-compose.yml; .env.example | the README steps for restore, build, test and start (with the connection string from an environment variable) were run in a fresh clone |
| DEL-02 | Not done: no container runtime, so the image was not built and the non-root user was not checked | Dockerfile; .dockerignore; .github/workflows/ci.yml | none: `docker build` cannot run here |
| DEL-05 | Not done: the README steps that need Docker (compose, migrations update against the container) were not run; the rest of the steps work in a fresh clone | README.md; docs/architecture.md; docs/decisions/adr-001-clean-architecture.md; docs/decisions/adr-002-single-solution-layout.md; docs/decisions/adr-003-postgresql-with-ef-core.md; docs/decisions/adr-004-jwt-bearer-and-permission-policies.md; docs/decisions/adr-005-envelope-and-problem-details.md | fresh clone in an empty folder with the build output and local settings removed: restore, build, format check, test |
| OPS-04 | Done | docs/compliance-report.md | the main table has 51 rows, equal to the 51 items whose trigger is satisfied; the second table lists the other 14 items |

### Items not applicable from the start

| ID | Choice answer that makes it not apply |
|---|---|
| API-16 | API09 = "Code-first (OpenAPI generated from code)" |
| SEC-03 | I03 = "Not needed" |
| SEC-06 | I04 = "No" |
| SEC-07 | SEC04 = "No" |
| INT-02 | B02 = "None" |
| INT-04 | B04 = "None" |
| INT-05 | B05 = "None" |
| INT-06 | B06 = "None" |
| INT-07 | B07 = "None" |
| TST-05 | T04.ARCH = "No" |
| TST-06 | T04.E2E = "No" |
| OPS-01 | P03 = "Prototype / proof of concept" |
| OPS-02 | P03 = "Prototype / proof of concept" |
| OPS-03 | P03 = "Prototype / proof of concept" |

### Changes to existing files

1. `src/Acme.Orders.Infrastructure/Settings/ExternalReferenceSettings.cs`: `RetryCount` range changed from `0..5` to `1..5`, because the resilience handler rejects zero retry attempts.
2. The folder already held a partial build of SPEC-001 and parts of later passes when this run started. Each existing file was checked against the specs and kept, except the change above.
