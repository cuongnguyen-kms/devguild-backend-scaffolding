# Acme.Orders

Order management API for small retail shops, used by shop staff. This is a prototype (proof of concept).
Choices behind this project are recorded in [docs/choices.md](docs/choices.md). The architecture is in [docs/architecture.md](docs/architecture.md).

## Prerequisites

1. .NET SDK 10.0.404 or a later 10.0 feature band. The SDK version is pinned in `global.json`.
2. Docker, to start the local database and to run the tests that use a PostgreSQL container.

## Run locally

1. Copy `.env.example` to `.env` and replace each `<change-me>` with a local value. `.env` is git-ignored.
2. Start the local database:

   ```bash
   docker compose up -d
   ```

3. Store the connection string in the user secrets of the API project. Use the same password as `POSTGRES_PASSWORD` in `.env`:

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme-orders;Username=app;Password=<your-password>" --project src/Acme.Orders.Api
   ```

4. Apply the migrations (a separate step, never run by the application in Production):

   ```bash
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   ```

   `dotnet ef` starts the application host, so set `Database__ConnectionString` in the environment first. Use any placeholder value when you only add a migration.

5. Build and run:

   ```bash
   dotnet build
   dotnet run --project src/Acme.Orders.Api --launch-profile http
   ```

   The service listens on the `applicationUrl` of the `http` profile in `src/Acme.Orders.Api/Properties/launchSettings.json` (`http://localhost:5083`).

6. Check it:

   ```bash
   curl http://localhost:5083/health/live
   curl http://localhost:5083/health/ready
   ```

   Liveness returns 200 while the process runs. Readiness returns 200 when the database answers and 503 when it does not.

7. Call the API in Development. Get a token from the development token endpoint, then use it:

   ```bash
   curl -X POST http://localhost:5083/dev/token -H "Content-Type: application/json" -d '{"subject":"me","permissions":["products:read","products:write","products:delete"]}'
   curl http://localhost:5083/api/v1/products -H "Authorization: Bearer <token>"
   ```

   The development token endpoint exists only in Development. A token is valid for one run of the process.
   Swagger UI is at `http://localhost:5083/swagger` in Development. It is off in Production unless `Documentation:Enabled` is true.

## Tests

```bash
dotnet test
```

The tests that need a PostgreSQL container are skipped, with a reason, when Docker is not available.
To collect coverage and build the report:

```bash
dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

Quality checks that CI also runs:

```bash
dotnet restore --locked-mode
dotnet format --verify-no-changes
dotnet build -warnaserror
```

## Configuration

Settings come from `appsettings.json`, the file of the environment, user secrets, environment variables (a double underscore replaces the colon) and the secret store outside Development. A required setting that is missing or invalid stops startup with a message that names the key.

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Database:Provider` | Database provider (`PostgreSQL`) | yes | `PostgreSQL` |
| `Database:ConnectionString` | Connection string. A secret | yes | none (set it in user secrets or the secret store) |
| `Database:CommandTimeoutSeconds` | Command timeout, 1 to 300 | yes | `30` |
| `Authentication:Authority` | Token issuer (OIDC authority). Set per deployment | yes | empty in the base file, `https://dev-issuer.invalid/` in Development |
| `Authentication:Audience` | Expected token audience | yes | `acme-orders-api` |
| `Shutdown:TimeoutSeconds` | Shutdown timeout, 1 to 300 | yes | `30` |
| `Limits:MaxBodyBytes` | Maximum request body size in bytes | yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout, 1 to 300 | yes | `30` |
| `RateLimit:Permits` | Requests allowed per window and caller | yes | `100` |
| `RateLimit:WindowSeconds` | Rate limit window | yes | `60` |
| `Cors:AllowedOrigins` | Allowed origins, an explicit list | yes | `["http://localhost:3000"]` |
| `Documentation:Enabled` | Serve Swagger UI and the OpenAPI document | yes | `false`, `true` in Development |
| `Secrets:SecretName` | AWS Secrets Manager secret to load outside Development. Empty means none | no | empty (set in Staging and Production files) |
| `Secrets:Region` | AWS region of that secret. Needed when `SecretName` is set | no | empty (`eu-west-1` in Staging and Production files) |
| `Worker:IntervalSeconds` | Interval of the sample cleanup job | yes | `300` |
| `Worker:MaxAttempts` | Attempts per run of the sample job | yes | `3` |
| `ExternalReference:BaseUrl` | Base URL of the sample external system | yes | `https://reference.example.com/` |
| `ExternalReference:TimeoutSeconds` | Timeout of the sample external client | yes | `10` |
| `ExternalReference:ApiKey` | API key for the sample external system. A secret | no | empty |
| `Seed:Enabled` | Seed development data (Development only) | no | `true` |
| `Serilog:MinimumLevel:Default` | Minimum log level | no | `Information`, `Debug` in Development |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP exporter endpoint. With no value no exporter is added | no | none |
| `POSTGRES_PASSWORD` | Password for the local database container (`.env` only) | yes for Docker Compose | none |

Staging and Production files hold no secret value. In deployed environments the secret store (AWS Secrets Manager) supplies `Database:ConnectionString` and the other secrets. The secret holds a JSON object whose keys are configuration keys.

## Project structure

```text
Acme.Orders.slnx                 solution
global.json                      pins the SDK
Directory.Build.props            shared build settings (nullable, analyzers, warnings as errors, lock files)
Directory.Packages.props         every package version, in one place
.editorconfig                    shared formatter and analyzer settings
docker-compose.yml               local database
Dockerfile, .dockerignore        container image
.env.example                     placeholder secrets file (the real .env is git-ignored)
.github/                         CI workflow and dependency update schedule
docs/                            choices, architecture, decision records, compliance report
src/
  Acme.Orders.Domain/            entities and domain errors (no package references)
    Common/  Products/
  Acme.Orders.Application/       use cases, contracts, validators, mapping
    Common/  Products/
  Acme.Orders.Infrastructure/    EF Core, migrations, idempotency store, worker, HTTP client, secret store
    Persistence/  Products/  Idempotency/  Integrations/  Secrets/  Migrations/
  Acme.Orders.Api/               endpoints, pipeline, composition root
    Errors/  Filters/  Health/  Logging/  Middleware/  Products/  Security/  Settings/  Properties/
tests/
  Acme.Orders.UnitTests/         unit tests (xUnit, NSubstitute)
    Products/
  Acme.Orders.IntegrationTests/  tests that start the real application
    Infrastructure/  Integrations/  Pipeline/  Products/  Security/
```

Dependency directions:

1. Api depends on Application and Domain. It references Infrastructure for the composition root only (`Program.cs`).
2. Infrastructure depends on Application and Domain.
3. Application depends on Domain.
4. Domain depends on nothing.

## Naming conventions

| Item | Rule | Example |
|---|---|---|
| Project | `Acme.Orders.<Layer>` | `Acme.Orders.Application` |
| Test project | `Acme.Orders.<Kind>Tests` | `Acme.Orders.UnitTests` |
| File | One main type per file. The file name equals the type name | `ProductService.cs` |
| Entity | PascalCase, singular | `Product` |
| Module folder | PascalCase, plural, the same in every project | `Products` |
| Endpoint path | kebab-case, plural nouns, no verbs | `/api/v1/products/{id}` |
| Database table | snake_case, plural | `products` |
| Database column | snake_case | `created_at` |
| Decision record | `adr-nnn-<topic>.md` | `adr-001-clean-architecture.md` |

## Sample log line

Outside Development, logs are JSON with these eight fields. The correlation ID, trace ID and user ID are `null` when the entry is not written during a request.

```json
{"timestamp":"2026-12-02T17:05:29.8135166Z","level":"Warning","message":"Request failed with status 404 (NotFoundException)","correlationId":"c0008c33884941daae1213c43112bf14","traceId":"37f0851c8df632eb4d5785fceb71aa55","userId":"user-1","environment":"Production","version":"1.0.0.0"}
```

## Sample resource: the reference pattern

`products` is the reference pattern for every later feature. It goes through all four layers and has unit and integration tests. To add the next feature, copy it in this order:

1. Entity in `Acme.Orders.Domain/<Feature>/`, based on `BaseEntity`.
2. Entity configuration in `Acme.Orders.Infrastructure/<Feature>/` and a migration (`dotnet ef migrations add Add<Feature> --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api --output-dir Migrations`).
3. Repository interface in Application, implementation in Infrastructure, registered in `AddInfrastructure`.
4. Requests, responses, mapper and validators in `Acme.Orders.Application/<Feature>/`.
5. Application service, registered in `AddApplication`.
6. Endpoints in `Acme.Orders.Api/<Feature>/`, mapped from `MapApi`.
7. Permission constants in `Security/Permissions.cs` (one policy per permission is registered from the list `Permissions.All`).
8. Unit tests for the service and integration tests for the endpoints.

Idempotency: send an `Idempotency-Key` header on `POST /api/v1/products`. A replay returns the stored response, the same key with another body returns 422, and a request that finds the same key still in progress returns 409.

API versions: the path holds the version (`/api/v1`). A deprecated version is marked with `HasDeprecatedApiVersion`. No version is deprecated yet.
