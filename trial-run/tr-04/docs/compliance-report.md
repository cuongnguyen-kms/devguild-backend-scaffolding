# Compliance Report

Project: `Acme.Orders`
Date: `2026-12-03`
Applicable items: `51`

Environment of the run: .NET SDK 10.0.404, no Docker, no database, no CI system, no `gitleaks`. Container tests (15 `DockerFact` tests) were skipped. CI-named checks follow `checklist/index.md` ("When a check cannot run as written"): the pipeline file exists and the same command was run locally.

Command results of the final run: `dotnet restore --locked-mode` pass; `dotnet format --verify-no-changes` pass; `dotnet build -warnaserror` 0 warnings, 0 errors; `dotnet test` 19 unit tests passed; 33 integration tests passed, 15 skipped (no Docker). Coverage over the full suite: line coverage 56.3% (skipped container tests lower the figure; see `coverage/Summary.txt` after a run).

| ID | Result | Files | Tests |
|---|---|---|---|
| `CB-01` | Done | `README.md`; `global.json`; `Acme.Orders.slnx` | fresh `git clone` then `dotnet restore --locked-mode`, `dotnet build` and `dotnet test` pass; `dotnet run --project src/Acme.Orders.Api --launch-profile http` started and answered `/health/live` with 200 (connection string given by environment variable) |
| `CB-02` | Done | `README.md` (Project structure, Naming conventions); `src/Acme.Orders.Domain/Acme.Orders.Domain.csproj` | README tree compared with the repository; Domain csproj has no package and no project reference |
| `CB-03` | Done | `src/Acme.Orders.Api/Program.cs`; `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Application/DependencyInjection.cs`; `src/Acme.Orders.Infrastructure/DependencyInjection.cs` | read `Program.cs`: it calls `AddApplication`, `AddInfrastructure`, `AddApi` and registers no individual service |
| `CB-04` | Done | `src/Acme.Orders.Api/Settings/ApiSettings.cs`; `src/Acme.Orders.Infrastructure/Settings/InfrastructureSettings.cs` | started with no connection string: `OptionsValidationException` naming `DatabaseSettings` and `ConnectionString` |
| `CB-05` | Done | `.gitignore`; `.env.example` | `.gitignore` lists `.env`; pattern scan of the repository for keys and non-placeholder passwords found nothing (gitleaks not installed; see SEC-08) |
| `CB-06` | Done | `.editorconfig`; `.github/workflows/ci.yml` | local run: `dotnet format --verify-no-changes` passes; a badly formatted temporary file made it fail (removed afterwards) |
| `CB-07` | Done | `Directory.Build.props`; `.editorconfig` | local run: `dotnet build -warnaserror` 0 warnings, 0 errors |
| `CB-08` | Done | `Directory.Packages.props`; `packages.lock.json` in each project | no `Version=` in any project file; `dotnet restore --locked-mode` passes |
| `API-01` | Not done: no database and no container runtime, so the five operations were not run through every layer | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs`; `src/Acme.Orders.Application/Products/ProductService.cs`; `src/Acme.Orders.Infrastructure/Products/ProductRepository.cs` | `ProductEndpointTests` (skipped: Docker missing); `ProductHttpContractTests` ran the HTTP layer over an in-memory service; `ProductServiceTests` ran the service over a test double |
| `API-02` | Done | `src/Acme.Orders.Api/DependencyInjection.cs` | `ProductHttpContractTests.Create_returns_201_with_location_etag_and_envelope` (versioned path, `api-supported-versions` header, `meta.apiVersion` 1.0) |
| `API-03` | Done | `src/Acme.Orders.Api/ApiPipeline.cs`; `src/Acme.Orders.Api/DependencyInjection.cs` | `PipelineTests.Swagger_ui_script_lists_the_openapi_document`; `PipelineTests.Openapi_document_has_kebab_case_plural_paths_and_no_entity_schema` |
| `API-04` | Done | `src/Acme.Orders.Application/Products/ProductContracts.cs`; `src/Acme.Orders.Api/Http/ValidationFilter.cs` | `PipelineTests.Invalid_create_request_returns_400_with_an_error_for_the_failing_field`; `ProductValidatorTests` |
| `API-05` | Done | `src/Acme.Orders.Api/Http/EnvelopeFilter.cs` | `ProductHttpContractTests` (201, 200, list meta, 204 has no body) |
| `API-06` | Done | `src/Acme.Orders.Api/Http/GlobalExceptionHandler.cs`; `src/Acme.Orders.Api/DependencyInjection.cs` | `PipelineTests` for 400, 401, 403, 404, 405, 413, 415 and `RateLimitTests` for 429; `ProductHttpContractTests` for 409 and 404; 412 asserted in `ProductHttpContractTests` (status only) |
| `API-07` | Done | `src/Acme.Orders.Api/Http/GlobalExceptionHandler.cs` | `ErrorHandlingTests.Thrown_exception_returns_a_safe_500_and_writes_one_error_log_entry` |
| `API-08` | Done | `src/Acme.Orders.Application/Products/ProductContracts.cs` | `PipelineTests.Openapi_document_has_kebab_case_plural_paths_and_no_entity_schema` (no `Product` schema) |
| `API-09` | Done | `src/Acme.Orders.Application/Products/ProductContracts.cs`; `src/Acme.Orders.Infrastructure/Products/ProductRepository.cs` | `PipelineTests.Page_size_above_the_maximum_returns_400`; `PipelineTests.Unknown_sort_field_returns_400`; `ProductValidatorTests` (the paging, sorting and owner filter against a database are in skipped `ProductEndpointTests.List_returns_200_with_paging_meta_and_sorts_descending`) |
| `API-10` | Not done: the idempotency store is a database table and no database is available | `src/Acme.Orders.Api/Http/IdempotencyFilter.cs`; `src/Acme.Orders.Infrastructure/Idempotency/EfIdempotencyStore.cs` | `ProductEndpointTests` replay, 422 and 409 tests (skipped: Docker missing) |
| `API-11` | Done | `src/Acme.Orders.Api/DependencyInjection.cs` | `RateLimitTests.Exceeding_the_limit_returns_429_with_retry_after_in_the_error_format` |
| `API-12` | Done | `src/Acme.Orders.Api/DependencyInjection.cs` | `PipelineTests.Request_from_an_unlisted_origin_gets_no_cors_headers`; `PipelineTests.Request_from_a_listed_origin_gets_the_cors_header` |
| `API-13` | Done | `src/Acme.Orders.Api/Http/SecurityHeadersMiddleware.cs`; `src/Acme.Orders.Api/ApiPipeline.cs` | `PipelineTests.Oversized_body_returns_413_in_the_error_format`; `PipelineTests.Authenticated_response_carries_the_security_headers` (HTTPS redirect and HSTS outside Development are in code and not covered by a test) |
| `API-14` | Done | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs` | `PipelineTests.Openapi_document_has_kebab_case_plural_paths_and_no_entity_schema` |
| `API-15` | Done | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs` | `ProductHttpContractTests` assert status codes and the Location header for create, get, list, update and delete over an in-memory service (the database-backed variants in `ProductEndpointTests` were skipped) |
| `SEC-01` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Api/Auth/DevTokenService.cs` | `PipelineTests` no token, expired token (-3600 s), wrong audience: all 401 |
| `SEC-02` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Application/Common/Abstractions.cs`; `src/Acme.Orders.Application/Products/ProductService.cs` | `PipelineTests.Missing_permission_returns_403_in_the_error_format`; `ProductServiceTests` (another user's product gives not found, mapped to 404); HTTP-level cross-user 404 is in skipped `ProductEndpointTests.Another_users_product_returns_404` |
| `SEC-04` | Not done: gitleaks is not installed, so the repository scan did not run; no image was built (no Docker) | `.env.example`; `src/Acme.Orders.Api/appsettings*.json`; `src/Acme.Orders.Api/Program.cs` | pattern scan only (no secrets found); `.github/workflows/ci.yml` holds the gitleaks step |
| `SEC-05` | Done | `src/Acme.Orders.Api/Logging/LoggingSupport.cs` | `PipelineTests.Log_output_masks_sensitive_properties` |
| `SEC-08` | Not done: the secret scanner (gitleaks) is not installed, so the CI command cannot run locally | `.github/workflows/ci.yml`; `.github/dependabot.yml` | local run: `dotnet list package --vulnerable --include-transitive` reports no vulnerable packages; the High or Critical gate is in `ci.yml` |
| `DAT-01` | Done | `src/Acme.Orders.Application/Common/Abstractions.cs`; `src/Acme.Orders.Infrastructure/Persistence/EfRepository.cs` | `ProductServiceTests` replace `IProductRepository` and `IUnitOfWork` with doubles |
| `DAT-02` | Done | `src/Acme.Orders.Infrastructure/DependencyInjection.cs` | code review: the provider switch and the Npgsql types are only in the Infrastructure project |
| `DAT-03` | Not done: no database or container runtime | `src/Acme.Orders.Infrastructure/Migrations/` | `ProductEndpointTests.Migrations_apply_to_an_empty_database` (skipped); `dotnet ef migrations has-pending-model-changes` reports none |
| `DAT-04` | Not done: no database or container runtime | `src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs`; `src/Acme.Orders.Domain/Common/BaseEntity.cs` | `ProductEndpointTests` stale save and audit field tests (skipped) |
| `DAT-05` | Not done: no database or container runtime | `src/Acme.Orders.Infrastructure/Products/ProductConfiguration.cs`; `src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs` | `ProductEndpointTests.Duplicate_sku_returns_409_from_the_unique_constraint` (skipped); the migration holds the unique index `IX_products_sku` |
| `DAT-06` | Not done: no database or container runtime | `src/Acme.Orders.Infrastructure/Seeding/DevelopmentDataSeeder.cs`; `src/Acme.Orders.Api/SeedingExtensions.cs` | `ProductEndpointTests.Running_the_seeder_twice_changes_nothing` (skipped) |
| `INT-01` | Done | `src/Acme.Orders.Infrastructure/Workers/SampleJobWorker.cs` | `WorkerTests.Worker_runs_the_sample_job_and_logs_a_run` (host starts, job logs a run, host stops cleanly) |
| `INT-03` | Done | `src/Acme.Orders.Infrastructure/ExternalReference/ExternalReferenceClient.cs`; `src/Acme.Orders.Infrastructure/ExternalReference/CorrelationForwardingHandler.cs`; `tests/Acme.Orders.IntegrationTests/Support/FakeExternalReferenceClient.cs` | `ExternalReferenceClientTests` (success, provider error, timeout, correlation forwarding) with a stub handler instead of a network server |
| `INT-08` | Done | `src/Acme.Orders.Application/Acme.Orders.Application.csproj`; `src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs` | the Application csproj has no cloud SDK reference; Development reads no cloud service (the secret store is read outside Development only) |
| `OBS-01` | Done | `src/Acme.Orders.Api/Program.cs` | search of `src/` for `Console.Write` and `Serilog.Log` calls finds none outside `Program.cs` |
| `OBS-02` | Done | `src/Acme.Orders.Api/Http/CorrelationMiddleware.cs` | `PipelineTests.Correlation_id_from_the_request_is_returned_and_logged` |
| `OBS-03` | Done | `src/Acme.Orders.Api/Logging/LoggingSupport.cs`; `README.md` | sample log line in README shows all eight fields (taken from a real Staging run) |
| `OBS-04` | Done | `src/Acme.Orders.Api/ApiPipeline.cs` | `PipelineTests.Liveness_returns_200_and_readiness_returns_503_when_the_database_is_down` (no database available, so readiness 200 against a live database was not run) |
| `OBS-05` | Not done: no database, so a trace with database spans cannot be shown | `src/Acme.Orders.Api/DependencyInjection.cs` | none, HTTP and EF Core instrumentation is registered and not observed |
| `OBS-06` | Done | `.editorconfig` | removing the token from one `FirstOrDefaultAsync` call made `dotnet build` fail with CA2016 (change reverted) |
| `TST-01` | Done | `tests/Acme.Orders.UnitTests/Products/ProductServiceTests.cs`; `tests/Acme.Orders.UnitTests/Products/ProductValidatorTests.cs` | `dotnet test tests/Acme.Orders.UnitTests`: 19 passed |
| `TST-02` | Done | `coverlet.runsettings`; `.github/workflows/ci.yml` | local run: `dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults` then ReportGenerator wrote `coverage/`; CI uploads `TestResults` |
| `TST-03` | Not done: 15 integration tests need a PostgreSQL container and were skipped (33 other integration tests passed) | `tests/Acme.Orders.IntegrationTests/` | `dotnet test tests/Acme.Orders.IntegrationTests`: 33 passed, 15 skipped |
| `TST-04` | Done | `tests/Acme.Orders.IntegrationTests/PipelineTests.cs`; `tests/Acme.Orders.UnitTests/Products/ProductServiceTests.cs` | 401 and 403 integration tests ran; the other-user 404 ran at service level in unit tests, and its HTTP variant `ProductEndpointTests.Another_users_product_returns_404` was skipped |
| `DEL-01` | Not done: `docker compose up -d` could not run (no container runtime) | `docker-compose.yml`; `README.md` | the build, test and run steps of the README were run; the compose step was not |
| `DEL-02` | Not done: no container runtime, so no image was built and no non-root check was run | `Dockerfile`; `.dockerignore`; `.github/workflows/ci.yml` | none |
| `DEL-05` | Not done: the README steps that need Docker were not run | `README.md`; `docs/architecture.md`; `docs/decisions/` | a fresh clone built and tested from the README commands |
| `OPS-04` | Done | `docs/compliance-report.md` | 51 rows, equal to the 51 applicable items |

### Items not applicable from the start

| ID | Choice answer that makes it not apply |
|---|---|
| `API-16` | `API09 = "Code-first (OpenAPI generated from code)"` |
| `SEC-03` | `I03 = "Not needed"` |
| `SEC-06` | `I04 = "No"` |
| `SEC-07` | `SEC04 = "No"` |
| `INT-02` | `B02 = "None"` |
| `INT-04` | `B04 = "None"` |
| `INT-05` | `B05 = "None"` |
| `INT-06` | `B06 = "None"` |
| `INT-07` | `B07 = "None"` |
| `TST-05` | `T04.ARCH = "No"` |
| `TST-06` | `T04.E2E = "No"` |
| `OPS-01` | `P03 = "Prototype / proof of concept"` |
| `OPS-02` | `P03 = "Prototype / proof of concept"` |
| `OPS-03` | `P03 = "Prototype / proof of concept"` |

### Changes made to existing files

- None to user files. Items that did not meet the written requirement and were fixed while building: the `.editorconfig` has `CA1707` off for `tests/`, because the standard's own sample test names use underscores; a `.gitattributes` with `* text=auto eol=lf` was added, because `core.autocrlf=true` on Windows gave a clone with CRLF line endings and `dotnet format --verify-no-changes` failed there.
