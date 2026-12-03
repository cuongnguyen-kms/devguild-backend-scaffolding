# Compliance Report

Project: `Acme.Orders`
Date: `2026-12-02`
Applicable items: `51`

No CI system and no container runtime (Docker) were available. A check that names CI counts as passed when its commands pass in a local run (`local run: <command>`). A check that needs PostgreSQL, a container or a deployed pipeline is `Not done` with that reason. The tests and files for these items exist. The tests that need the container are marked with `DockerFact` and are skipped, not failed, when Docker is missing.

| ID | Result | Files | Tests |
|---|---|---|---|
| `CB-01` | Done | `README.md`; `global.json`; `Acme.Orders.slnx` | local run: `dotnet build` (0 warnings, 0 errors); `dotnet run --project src/Acme.Orders.Api --launch-profile http` started and `/health/live` returned 200 |
| `CB-02` | Done | `README.md` (Project structure, Naming conventions); `docs/architecture.md`; `src/Acme.Orders.Domain/Acme.Orders.Domain.csproj` | tree compared with the repository; the Domain project file has no PackageReference and no ProjectReference |
| `CB-03` | Done | `src/Acme.Orders.Api/Program.cs`; `src/*/DependencyInjection.cs` | read `Program.cs`: it calls `AddApplication`, `AddInfrastructure` and `AddApi` only |
| `CB-04` | Done | `src/Acme.Orders.Api/Settings/ApiSettings.cs`; `src/Acme.Orders.Infrastructure/Persistence/DatabaseSettings.cs` | local run: start without `Database:ConnectionString` stops with `OptionsValidationException` naming `ConnectionString`; `Shutdown__TimeoutSeconds=0` stops naming `TimeoutSeconds` |
| `CB-05` | Done | `.gitignore` (`.env`); `.env.example`; `src/Acme.Orders.Api/Acme.Orders.Api.csproj` (user secrets id) | local run: pattern search of 131 files found no secret value (gitleaks is not installed) |
| `CB-06` | Done | `.editorconfig`; `.github/workflows/ci.yml` | local run: `dotnet format --verify-no-changes` exit 0; an added blank-line change made it exit 2 |
| `CB-07` | Done | `Directory.Build.props`; `.editorconfig` | local run: `dotnet build --no-restore -warnaserror` 0 warnings, 0 errors |
| `CB-08` | Done | `Directory.Packages.props`; `src/*/packages.lock.json`; `tests/*/packages.lock.json` | no `Version="` in any project file; local run: `dotnet restore --locked-mode` passed |
| `API-01` | Not done: no container runtime, so the integration tests of the five operations cannot run | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs`; `src/Acme.Orders.Application/Products/`; `src/Acme.Orders.Domain/Products/Product.cs`; `src/Acme.Orders.Infrastructure/Products/` | written, skipped: `ProductsApiTests`; run: 11 unit tests of `ProductService` |
| `API-02` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Api/Products/ProductsEndpoints.cs` | `PipelineTests.Page_size_above_the_maximum_returns_400_and_the_response_reports_the_api_versions` |
| `API-03` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Api/ApiPipeline.cs` | `OpenApiTests.Document_lists_every_sample_endpoint_declares_bearer_and_holds_no_entity_schema`; `OpenApiTests.Documentation_page_is_served_with_the_version_selector_entry` |
| `API-04` | Done | `src/Acme.Orders.Application/Products/ProductValidators.cs`; `src/Acme.Orders.Api/Filters/ValidationFilter.cs` | `PipelineTests.Invalid_create_request_returns_400_with_an_error_per_field`; `ProductValidatorTests` |
| `API-05` | Not done: the contract test of every JSON success shape and the 204 check need the database | `src/Acme.Orders.Api/Filters/SuccessEnvelopeFilter.cs`; `src/Acme.Orders.Api/Filters/EnvelopeResult.cs` | written, skipped: `ProductsApiTests.Create_returns_201_with_location_etag_and_the_envelope`; `ProductsApiTests.Get_update_list_and_delete_work_for_the_owner` |
| `API-06` | Not done: 409 and 412 over HTTP need the database. The status codes 400, 401, 403, 404, 405, 413, 415, 429 and 500 were checked | `src/Acme.Orders.Api/Errors/GlobalExceptionHandler.cs`; `src/Acme.Orders.Api/DependencyInjection.cs` | `PipelineTests` (each of the codes above asserts the same shape with `traceId` and `correlationId`); `ErrorHandlerTests` (409, 412 mapping); written, skipped: duplicate sku and stale if-match tests |
| `API-07` | Done | `src/Acme.Orders.Api/Errors/GlobalExceptionHandler.cs` | `ErrorHandlerTests.Unexpected_exception_returns_500_with_a_generic_body_and_logs_one_error_outside_development`; `PipelineTests.Request_that_reaches_a_database_that_is_down_returns_500_in_the_error_format` |
| `API-08` | Done | `src/Acme.Orders.Application/Products/ProductMapper.cs`; `src/Acme.Orders.Application/Products/ProductRequests.cs` | `OpenApiTests.Document_lists_every_sample_endpoint_declares_bearer_and_holds_no_entity_schema` (no `Product` schema) |
| `API-09` | Done | `src/Acme.Orders.Application/Products/ProductValidators.cs`; `src/Acme.Orders.Infrastructure/Products/ProductRepository.cs` | `PipelineTests.Page_size_above_the_maximum_returns_400_and_the_response_reports_the_api_versions`; `PipelineTests.Unknown_sort_field_returns_400`; `ProductValidatorTests` |
| `API-10` | Not done: the replay, mismatch and concurrent-duplicate tests need the database | `src/Acme.Orders.Api/Filters/IdempotencyFilter.cs`; `src/Acme.Orders.Infrastructure/Idempotency/`; `src/Acme.Orders.Infrastructure/Migrations/*AddIdempotencyRecords.cs` | written, skipped: `ProductsApiTests.Idempotency_replays_the_stored_response_and_rejects_a_different_body`; `ProductsApiTests.Idempotency_store_reports_a_concurrent_duplicate_as_in_progress` |
| `API-11` | Done | `src/Acme.Orders.Api/DependencyInjection.cs` | `PipelineTests.Request_over_the_rate_limit_returns_429_with_retry_after_in_the_error_format` |
| `API-12` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Api/Settings/ApiSettings.cs` | `PipelineTests.Request_from_an_unlisted_origin_gets_no_cors_headers_and_a_listed_origin_does` |
| `API-13` | Done | `src/Acme.Orders.Api/Middleware/SecurityHeadersMiddleware.cs`; `src/Acme.Orders.Api/ApiPipeline.cs` | `PipelineTests.Oversized_body_returns_413_in_the_error_format`; `PipelineTests.Responses_carry_the_nosniff_header`; `PipelineTests.Missing_permission_returns_403_in_the_error_format_with_no_store` (the HTTPS redirect and HSTS run outside Development and have no test) |
| `API-14` | Done | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs` | `OpenApiTests.Paths_hold_plural_kebab_case_nouns_and_no_verbs` |
| `API-15` | Not done: the status code and Location assertions for each CRUD operation need the database | `src/Acme.Orders.Api/Products/ProductsEndpoints.cs` | written, skipped: `ProductsApiTests`; run: 405 and 415 checks in `PipelineTests` |
| `SEC-01` | Done | `src/Acme.Orders.Api/DependencyInjection.cs`; `src/Acme.Orders.Api/Security/DevTokenService.cs` | `PipelineTests.Request_without_a_token_returns_401_in_the_error_format`; `PipelineTests.Expired_token_returns_401`; `PipelineTests.Token_for_another_audience_returns_401` |
| `SEC-02` | Not done: the 404 for another user's resource needs the database. The 403 case passed | `src/Acme.Orders.Api/Security/Permissions.cs`; `src/Acme.Orders.Application/Products/ProductService.cs` | `PipelineTests.Missing_permission_returns_403_in_the_error_format_with_no_store`; `ProductServiceTests.GetAsync_throws_not_found_when_the_product_belongs_to_another_user`; written, skipped: `ProductsApiTests.Another_users_product_returns_404` |
| `SEC-04` | Not done: the scan of the container image needs Docker. The scan of the repository found nothing | `src/Acme.Orders.Api/appsettings.Staging.json`; `src/Acme.Orders.Api/appsettings.Production.json`; `src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs`; `Dockerfile` | local run: pattern search of the repository |
| `SEC-05` | Done | `src/Acme.Orders.Api/Logging/SensitiveDataDestructuringPolicy.cs` | `LoggingTests.Object_with_an_email_address_is_masked_in_the_log_output` |
| `SEC-08` | Done | `.github/workflows/ci.yml`; `.github/dependabot.yml` | local run: `dotnet list package --vulnerable --include-transitive` found none; the secret scan ran as a pattern search because gitleaks is not installed; the CI file was not run |
| `DAT-01` | Done | `src/Acme.Orders.Application/Common/IRepository.cs`; `src/Acme.Orders.Infrastructure/Persistence/EfRepository.cs` | `ProductServiceTests` (the repository is replaced with a NSubstitute double) |
| `DAT-02` | Done | `src/Acme.Orders.Infrastructure/DependencyInjection.cs` | read: the provider switch and every provider type are in the Infrastructure project |
| `DAT-03` | Not done: no PostgreSQL to apply the migrations to. The migrations were generated and `dotnet ef migrations has-pending-model-changes` reports none | `src/Acme.Orders.Infrastructure/Migrations/` | written, skipped: `ProductsApiTests.Migrations_apply_to_an_empty_database` |
| `DAT-04` | Not done: the stale-update and audit-field tests need the database | `src/Acme.Orders.Domain/Common/BaseEntity.cs`; `src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs` | written, skipped: `ProductsApiTests.Stale_save_returns_409_and_audit_fields_are_filled` |
| `DAT-05` | Not done: the duplicate insert test needs the database | `src/Acme.Orders.Infrastructure/Products/ProductConfiguration.cs`; `src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs` | written, skipped: `ProductsApiTests.Duplicate_sku_returns_409_from_the_unique_constraint` |
| `DAT-06` | Not done: running the seeder twice needs the database | `src/Acme.Orders.Infrastructure/Products/DevelopmentDataSeeder.cs`; `src/Acme.Orders.Api/DevelopmentSeeding.cs` | written, skipped: `ProductsApiTests.Seeder_run_twice_changes_nothing` |
| `INT-01` | Done | `src/Acme.Orders.Infrastructure/Integrations/IdempotencyCleanupWorker.cs`; `src/Acme.Orders.Infrastructure/Integrations/WorkerSettings.cs` | `WorkerTests` (the run logs each attempt with a correlation ID and stops at the attempt limit; the application stops within the timeout). The log line of a successful run needs the database |
| `INT-03` | Done | `src/Acme.Orders.Infrastructure/Integrations/ExternalReferenceClient.cs`; `src/Acme.Orders.Application/Common/IExternalReferenceClient.cs` | `ExternalReferenceClientTests` (success, error, timeout, with a fake message handler) |
| `INT-08` | Done | `src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs`; `src/Acme.Orders.Api/Settings/SecretStoreConfiguration.cs` | read: the Application project file has no cloud package; Development reads no cloud service (the secret store loads outside Development only) |
| `OBS-01` | Done | `src/Acme.Orders.Api/Logging/LoggingExtensions.cs` | local run: search found no `Console.Write` and no `Serilog.Log` call in `src/` |
| `OBS-02` | Done | `src/Acme.Orders.Api/Middleware/CorrelationMiddleware.cs`; `src/Acme.Orders.Api/Logging/RequestContextEnricher.cs` | `PipelineTests.Correlation_id_from_the_request_is_returned_and_one_is_generated_when_missing`; `LoggingTests.Correlation_id_is_put_in_the_log_scope_of_the_request`; `LoggingTests.Json_log_line_holds_exactly_the_eight_standard_fields` |
| `OBS-03` | Done | `src/Acme.Orders.Api/Logging/JsonLogFormatter.cs`; `README.md` (Sample log line) | `LoggingTests.Json_log_line_holds_exactly_the_eight_standard_fields`; local run: the Production process wrote JSON lines with all eight fields |
| `OBS-04` | Done | `src/Acme.Orders.Api/ApiPipeline.cs`; `src/Acme.Orders.Infrastructure/DependencyInjection.cs` | `PipelineTests.Readiness_returns_503_when_the_database_is_down_and_liveness_stays_200` |
| `OBS-05` | Not done: the database span needs the database. The incoming HTTP span was seen | `src/Acme.Orders.Api/DependencyInjection.cs` | `TracingTests.Request_produces_an_incoming_http_span`; written, skipped: `TracingTests.Request_that_reads_the_database_produces_a_database_span` |
| `OBS-06` | Done | `.editorconfig` (`dotnet_diagnostic.CA2016.severity = error`) | local run: a temporary file with an unforwarded token failed the build with CA2016; the file was removed |
| `TST-01` | Done | `tests/Acme.Orders.UnitTests/Products/` | local run: `dotnet test tests/Acme.Orders.UnitTests` 24 passed |
| `TST-02` | Done | `.github/workflows/ci.yml`; `tests/*/*.csproj` (coverlet.collector) | local run: `dotnet test --collect:"XPlat Code Coverage"` and ReportGenerator wrote `coverage/` (line coverage 50.4 percent, with 12 Docker tests skipped) |
| `TST-03` | Not done: 12 of the 52 integration tests need the container and were skipped. The other 40 passed | `tests/Acme.Orders.IntegrationTests/` | local run: `dotnet test tests/Acme.Orders.IntegrationTests` 40 passed, 12 skipped |
| `TST-04` | Not done: the 404 case (another user's resource) needs the database. The 401 and 403 cases passed | `tests/Acme.Orders.IntegrationTests/Pipeline/PipelineTests.cs`; `tests/Acme.Orders.IntegrationTests/Products/ProductsApiTests.cs` | `PipelineTests` (401, 403); written, skipped: `ProductsApiTests.Another_users_product_returns_404` |
| `DEL-01` | Not done: README steps 2 to 4 need Docker. Steps 5 and 6 (build, run, liveness, readiness 503) were run | `README.md`; `docker-compose.yml`; `.env.example` | local run: `dotnet build`; `dotnet run --project src/Acme.Orders.Api --launch-profile http`; `curl` of the health endpoints |
| `DEL-02` | Not done: no container runtime, so the image was not built and the non-root user was not checked | `Dockerfile`; `.dockerignore`; `.github/workflows/ci.yml` | none, Docker is not available |
| `DEL-05` | Not done: the README steps that need Docker were not run on a clean machine | `README.md`; `docs/architecture.md`; `docs/decisions/` | same local run as DEL-01 |
| `OPS-04` | Done | `docs/compliance-report.md` | row count compared with the count of applicable items: 51 and 51 |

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
