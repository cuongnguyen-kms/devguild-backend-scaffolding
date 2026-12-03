# Compliance Report

Project: `Acme.Orders`
Date: `2026-12-03`
Applicable items: `51`

Environment notes: no container runtime (Docker) and no CI system were available, and `gitleaks` is not installed. Items whose check needs a container or a database are `Not done` with that reason. Tests that need a PostgreSQL container are written and skipped with a reason (`DockerFact`). Items that name CI are `Done` only when the pipeline file holds the step and the same command passed in a local run (`local run: <command>`).

| ID | Result | Files | Tests |
|---|---|---|---|
| CB-01 | Done | README.md; global.json; Acme.Orders.slnx | local run: dotnet build (0 warnings); dotnet run --project src/Acme.Orders.Api --launch-profile http started and answered /health/live with 200. Not tested on a fresh clone (the repository has no commits) |
| CB-02 | Done | README.md; src/Acme.Orders.Domain/Acme.Orders.Domain.csproj | README "Project structure" tree compared with the repository; Domain csproj has no PackageReference and no ProjectReference |
| CB-03 | Done | src/Acme.Orders.Api/Program.cs; src/Acme.Orders.Application/DependencyInjection.cs; src/Acme.Orders.Infrastructure/DependencyInjection.cs; src/Acme.Orders.Api/DependencyInjection.cs | read Program.cs: only AddApplication, AddInfrastructure, AddApi |
| CB-04 | Done | src/Acme.Orders.Api/Settings/Settings.cs; src/Acme.Orders.Api/appsettings.json | local run with `--Authentication:Audience=` stopped startup with OptionsValidationException naming `Audience`; PipelineTests.Missing_required_setting_stops_startup_with_a_message_that_names_the_key |
| CB-05 | Done | .gitignore; .env.example | .gitignore contains `.env`; regex search of source, config, docs and workflow files found no secret value (gitleaks not installed, see SEC-08) |
| CB-06 | Done | .editorconfig; .github/workflows/ci.yml | local run: dotnet format --verify-no-changes passes; a temporary badly formatted file made it fail and was removed; pipeline file holds the format step |
| CB-07 | Done | Directory.Build.props; .editorconfig | local run: dotnet build reports 0 warnings, 0 errors |
| CB-08 | Done | Directory.Packages.props; packages.lock.json files; dotnet-tools.json | no Version attribute in PackageReference entries; local run: dotnet restore --locked-mode passes |
| API-01 | Not done: no container runtime, so the five operations were not run against a database | src/Acme.Orders.Api/Products/ProductsEndpoints.cs; src/Acme.Orders.Application/Products/ProductService.cs; src/Acme.Orders.Infrastructure/Products/ProductRepository.cs | ProductsApiTests.Create_get_list_update_and_delete_work_end_to_end (skipped); unit tests of ProductService (pass) |
| API-02 | Done | src/Acme.Orders.Api/DependencyInjection.cs | PipelineTests.Versioned_path_reports_supported_versions |
| API-03 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/ApiPipeline.cs | PipelineTests.Swagger_ui_and_openapi_document_list_the_sample_endpoints_without_entity_schemas |
| API-04 | Done | src/Acme.Orders.Application/Products/ProductContracts.cs; src/Acme.Orders.Api/Responses/ValidationFilter.cs | PipelineTests.Invalid_create_request_returns_400_with_a_field_error |
| API-05 | Done | src/Acme.Orders.Api/Responses/SuccessEnvelopeFilter.cs | ApiContractTests (real pipeline with a stub service: 200, 201, list with meta, 204 without body) |
| API-06 | Done | src/Acme.Orders.Api/Errors/GlobalExceptionHandler.cs; src/Acme.Orders.Api/DependencyInjection.cs | PipelineTests (400, 401, 403, 404, 405, 413, 415, 429, 500); ApiContractTests (404, 409, 412) |
| API-07 | Done | src/Acme.Orders.Api/Errors/GlobalExceptionHandler.cs | PipelineTests.Unexpected_exception_returns_a_safe_500_and_writes_one_error_log_entry |
| API-08 | Done | src/Acme.Orders.Application/Products/ProductContracts.cs | PipelineTests.Swagger_ui_and_openapi_document_list_the_sample_endpoints_without_entity_schemas (no Product schema) |
| API-09 | Done | src/Acme.Orders.Application/Products/ProductContracts.cs; src/Acme.Orders.Infrastructure/Products/ProductRepository.cs | PipelineTests.List_with_a_bad_page_size_or_sort_field_returns_400 (pageSize=101, sort=password, page=0); ProductValidatorTests |
| API-10 | Not done: needs the idempotency table in a database (no container runtime) | src/Acme.Orders.Api/Idempotency/IdempotencyFilter.cs; src/Acme.Orders.Infrastructure/Idempotency/IdempotencyStore.cs | ProductsApiTests.Idempotency_key_replays_rejects_a_different_body_and_a_concurrent_duplicate (skipped) |
| API-11 | Done | src/Acme.Orders.Api/DependencyInjection.cs | PipelineTests.Rate_limit_returns_429_with_retry_after_in_the_error_format |
| API-12 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/appsettings.json | PipelineTests.Origin_that_is_not_listed_gets_no_cors_headers; Origin_that_is_listed_gets_cors_headers |
| API-13 | Done | src/Acme.Orders.Api/Middleware/SecurityHeadersMiddleware.cs; src/Acme.Orders.Api/ApiPipeline.cs | PipelineTests.Oversized_body_returns_413_and_responses_carry_security_headers. HSTS and HTTPS redirect are configured outside Development and not asserted by a test |
| API-14 | Done | src/Acme.Orders.Api/Products/ProductsEndpoints.cs | PipelineTests.Swagger_ui_and_openapi_document_list_the_sample_endpoints_without_entity_schemas (route review: lowercase plural nouns, no verbs) |
| API-15 | Done | src/Acme.Orders.Api/Products/ProductsEndpoints.cs | ApiContractTests (status codes and Location for the five operations against a stub service); PipelineTests (405 Allow, 415); the database variants in ProductsApiTests are skipped |
| SEC-01 | Done | src/Acme.Orders.Api/DependencyInjection.cs; src/Acme.Orders.Api/Security/Security.cs | PipelineTests.Request_without_a_token_returns_401_in_the_error_format; Expired_and_wrong_audience_tokens_return_401 |
| SEC-02 | Done | src/Acme.Orders.Api/Security/Security.cs; src/Acme.Orders.Application/Products/ProductService.cs | PipelineTests.Missing_permission_returns_403_in_the_error_format; ProductServiceTests (another user's product gives NotFoundException); ApiContractTests.Another_users_resource_returns_404_for_the_caller. Database variant skipped |
| SEC-04 | Not done: image scan needs a built image (no container runtime) | src/Acme.Orders.Api/appsettings.Staging.json; src/Acme.Orders.Api/appsettings.Production.json; src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs | repository search found no secret values; Staging and Production files hold no secret |
| SEC-05 | Done | src/Acme.Orders.Api/Logging/Logging.cs | LoggingTests.Sensitive_properties_are_masked_in_log_output |
| SEC-08 | Not done: the secret scanner (gitleaks) is not installed, so the CI command could not run locally | .github/workflows/ci.yml; .github/dependabot.yml | local run: dotnet list package --vulnerable --include-transitive found none; gitleaks step is in the pipeline file |
| DAT-01 | Done | src/Acme.Orders.Application/Common/Abstractions.cs; src/Acme.Orders.Infrastructure/Persistence/EfRepository.cs | ProductServiceTests (repository replaced by a NSubstitute double) |
| DAT-02 | Done | src/Acme.Orders.Infrastructure/DependencyInjection.cs | read: the provider switch is the only place that names a provider and it is in Infrastructure |
| DAT-03 | Not done: no container runtime to apply the migrations to an empty database | src/Acme.Orders.Infrastructure/Migrations/ | ProductsApiTests.Migrations_apply_to_an_empty_database (skipped); dotnet ef migrations has-pending-model-changes reported none |
| DAT-04 | Not done: stale update and audit field checks need a database | src/Acme.Orders.Domain/Common/BaseEntity.cs; src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs | ProductsApiTests.Stale_update_returns_409_and_audit_fields_are_filled (skipped) |
| DAT-05 | Not done: duplicate insert check needs a database | src/Acme.Orders.Infrastructure/Products/ProductConfiguration.cs; src/Acme.Orders.Infrastructure/Persistence/AppDbContext.cs | ProductsApiTests.Duplicate_sku_returns_409_from_the_unique_constraint (skipped) |
| DAT-06 | Not done: seeder idempotency check needs a database | src/Acme.Orders.Infrastructure/Persistence/DevelopmentDataSeeder.cs; src/Acme.Orders.Api/DevelopmentSeeding.cs | ProductsApiTests.Running_the_seeder_twice_changes_nothing (skipped) |
| INT-01 | Not done: the sample job (purge of expired idempotency records) needs a database, so a successful run was not seen | src/Acme.Orders.Infrastructure/Workers/CleanupWorker.cs | none run; worker registered in AddInfrastructure |
| INT-03 | Done | src/Acme.Orders.Infrastructure/Integrations/ExternalReferenceClient.cs; src/Acme.Orders.Application/Common/IExternalReferenceClient.cs | ExternalReferenceClientTests (fake server: success, provider error, timeout) |
| INT-08 | Done | src/Acme.Orders.Infrastructure/Secrets/SecretStoreExtensions.cs | Application project has no cloud SDK reference; Development reads no cloud service (the secret store is read outside Development only) |
| OBS-01 | Done | src/Acme.Orders.Api/Logging/Logging.cs; src/Acme.Orders.Api/Program.cs | search: no Console.Write and no Serilog.Log call in source |
| OBS-02 | Done | src/Acme.Orders.Api/Middleware/CorrelationMiddleware.cs | PipelineTests.Correlation_id_is_returned_and_written_to_the_logs |
| OBS-03 | Done | src/Acme.Orders.Api/Logging/Logging.cs; README.md | LoggingTests.Json_log_line_has_the_eight_standard_fields; README "Sample log line" |
| OBS-04 | Done | src/Acme.Orders.Api/ApiPipeline.cs; src/Acme.Orders.Api/Health/ReadinessWriter.cs | PipelineTests.Liveness_returns_200_and_readiness_returns_503_without_a_database |
| OBS-05 | Not done: the database span needs a database; tracing is configured for incoming HTTP, outgoing HTTP and EF Core | src/Acme.Orders.Api/DependencyInjection.cs | none |
| OBS-06 | Done | .editorconfig; src/Acme.Orders.Api/DependencyInjection.cs | a temporary call to Task.Delay without the token made dotnet build fail with CA2016 and was removed |
| TST-01 | Done | tests/Acme.Orders.UnitTests/ | local run: dotnet test tests/Acme.Orders.UnitTests (19 passed) |
| TST-02 | Done | coverlet.runsettings; .github/workflows/ci.yml | local run: dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings, then reportgenerator; line coverage 55.7 percent (database tests skipped) |
| TST-03 | Not done: integration tests that need a PostgreSQL container were skipped (no container runtime) | tests/Acme.Orders.IntegrationTests/ | local run: dotnet test tests/Acme.Orders.IntegrationTests (31 passed, 9 skipped) |
| TST-04 | Done | tests/Acme.Orders.IntegrationTests/PipelineTests.cs; tests/Acme.Orders.IntegrationTests/ApiContractTests.cs | no token 401 and missing permission 403 in PipelineTests; another user's resource 404 in ProductServiceTests and ApiContractTests (the database variant in ProductsApiTests is skipped) |
| DEL-01 | Not done: docker compose could not be run (no container runtime) | docker-compose.yml; README.md | none |
| DEL-02 | Not done: no container runtime to build the image or run it as non-root | Dockerfile; .dockerignore; .github/workflows/ci.yml | none |
| DEL-05 | Not done: the README steps that use Docker were not run, and no clean machine was available | README.md; docs/architecture.md; docs/decisions/ | dotnet build, dotnet test and dotnet run commands from the README were run |
| OPS-04 | Done | docs/compliance-report.md | row count of the main table is 51 and equals the count of applicable items |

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
