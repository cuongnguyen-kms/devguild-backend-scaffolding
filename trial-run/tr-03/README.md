# Acme.Orders

Order management API for small retail shops, used by shop staff. This is a prototype / proof of concept. The first resource is `products`.

## Prerequisites

- .NET SDK `10.0.404` (pinned in `global.json`, roll forward `latestFeature`).
- Docker, for the local PostgreSQL database and for the integration tests that use a database container.
- A git client.

## Run locally

1. Copy `.env.example` to `.env` and replace each `<change-me>` with a local value. `.env` is git-ignored. Docker Compose reads `POSTGRES_PASSWORD` from it.
2. Store the connection string as a user secret (the value is never written to a file in the repository):

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme-orders;Username=app;Password=<your-local-password>" --project src/Acme.Orders.Api
   ```

3. Start the database, apply the migrations, run the API:

   ```bash
   docker compose up -d
   dotnet tool restore
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   dotnet build
   dotnet run --project src/Acme.Orders.Api --launch-profile http
   ```

   The API listens on `http://localhost:5118` (the `http` profile in `src/Acme.Orders.Api/Properties/launchSettings.json`).
   In Development the API also seeds three sample products for the user `dev-user` when the database is reachable.

4. Get a development token (Development only) and call the API:

   ```bash
   curl -s -X POST http://localhost:5118/dev/token -H "Content-Type: application/json" \
     -d '{"subject":"dev-user","permissions":["products:read","products:write","products:delete"]}'
   curl -s http://localhost:5118/api/v1/products -H "Authorization: Bearer <accessToken>"
   ```

- API documentation: `http://localhost:5118/swagger` (disabled in Production unless `Documentation:Enabled` is `true`).
- Liveness: `GET /health/live`. Readiness: `GET /health/ready` (503 when the database is down).

## Tests

```bash
dotnet test
```

Tests that need a PostgreSQL container are skipped with a reason when Docker is not available.
Coverage report: run `dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults`, then `dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools` and `.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"`.

## Configuration

Keys are in `src/Acme.Orders.Api/appsettings.json`. A key with an empty default must be supplied (user secret, environment variable, or the secret store). Use `__` instead of `:` in environment variables.

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Authentication:Authority` | Token issuer (OIDC authority). Set a real provider per deployment | yes | `https://auth.example.com` |
| `Authentication:Audience` | Expected token audience | yes | `acme-orders-api` |
| `Limits:MaxBodyBytes` | Maximum request body size in bytes (413 above it) | yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout | yes | `30` |
| `RateLimit:Permits` | Requests allowed per window per user or IP address | yes | `100` |
| `RateLimit:WindowSeconds` | Rate limit window | yes | `60` |
| `Cors:AllowedOrigins` | Explicit list of allowed browser origins | yes | `["https://app.example.com"]` |
| `Shutdown:TimeoutSeconds` | Graceful shutdown timeout | yes | `30` |
| `Documentation:Enabled` | Serve Swagger UI and the OpenAPI documents (`false` in Production) | yes | `true` |
| `Secrets:SecretName` | AWS Secrets Manager secret read outside Development. Empty means no store | no | empty (Staging and Production files name one) |
| `Secrets:Region` | AWS region of that secret, required when the secret name is set | no | empty |
| `Seed:Enabled` | Run the development seeder (Development only) | no | `true` |
| `Database:Provider` | Database provider (`PostgreSQL`) | yes | `PostgreSQL` |
| `Database:ConnectionString` | Connection string. A secret | yes | empty (user secret or environment) |
| `Database:CommandTimeoutSeconds` | Database command timeout | yes | `30` |
| `Idempotency:RetentionHours` | How long an idempotency key is kept | yes | `24` |
| `Worker:IntervalSeconds` | Interval of the cleanup worker (Development file: 60) | yes | `300` |
| `Worker:MaxAttempts` | Attempts per cleanup run | yes | `3` |
| `ExternalReference:BaseUrl` | Base URL of the sample external system | yes | `https://reference.example.com` |
| `ExternalReference:TimeoutSeconds` | Timeout of one call | yes | `5` |
| `ExternalReference:RetryCount` | Retries of a safe call | yes | `2` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP exporter endpoint. No export when empty | no | not set |
| `Serilog:MinimumLevel:Default` | Minimum log level | no | `Information` |

Secrets: `Database:ConnectionString` and `POSTGRES_PASSWORD` (see `.env.example`). Deployed environments read secrets from AWS Secrets Manager (`Secrets:*`). The Staging and Production files hold no secret value.

## Project structure

```text
Acme.Orders.slnx
global.json, Directory.Build.props, Directory.Packages.props, .editorconfig, coverlet.runsettings
docker-compose.yml, Dockerfile, .dockerignore, .env.example
.github/ (workflows/ci.yml, dependabot.yml)
docs/ (choices.md, architecture.md, decisions/, compliance-report.md)
src/
  Acme.Orders.Api/             endpoints, pipeline, error and response format, security, logging, settings
  Acme.Orders.Application/     use cases, interfaces, request and response types, validators, mapper
  Acme.Orders.Domain/          entities and business rules
  Acme.Orders.Infrastructure/  EF Core, repositories, migrations, worker, HTTP client, secret store
tests/
  Acme.Orders.UnitTests/
  Acme.Orders.IntegrationTests/
```

Dependency direction: Api references Application and Domain (and Infrastructure only in `Program.cs`, the composition root). Infrastructure references Application and Domain. Application references Domain. Domain references nothing. Domain has no package reference.

## Naming conventions

- Projects: `Acme.Orders.<Layer>`. Test projects: `Acme.Orders.<Kind>Tests`.
- One main type per file for the main types of a feature, file name equals the type name. Small related contracts may share a file (for example `Exceptions.cs`).
- Module folders use the plural PascalCase name (`Products`) in every project. Entity types are singular (`Product`).
- Endpoints: `/api/v1/<plural-kebab-case-noun>`, no verbs (`/api/v1/products/{id}`).
- Database: tables are plural snake_case (`products`), columns snake_case (`created_at`).
- Documents in `docs/decisions/`: `adr-nnn-<topic>.md`.

## Sample log line

Outside Development, logs are JSON with these eight fields:

```json
{"timestamp":"2026-12-02T18:01:58.8584052Z","level":"Warning","message":"Request failed with 400 (ValidationException, correlation de88235b2540456a8abde5478da96311)","correlationId":"de88235b2540456a8abde5478da96311","traceId":"bc813f76cc1af15dad7fa1e74ead7bdf","userId":"dev-user","environment":"Production","version":"1.0.0.0"}
```

`correlationId`, `traceId` and `userId` are `null` when the log entry is not written during a request.

## Reference pattern

The `products` resource is the reference pattern for every later feature. To add the next feature (for example `orders`):

1. Entity in `Domain/<Plural>/` (inherits `BaseEntity`, private setters, factory method, business rules).
2. Entity configuration in `Infrastructure/<Plural>/` (table, key, max lengths, unique index) and a migration (`dotnet ef migrations add Add<Entity> --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api --output-dir Migrations`, with `Database__ConnectionString` set to a placeholder value in the same command).
3. Repository interface in `Application/<Plural>/` and implementation in `Infrastructure/<Plural>/`.
4. Request, response types and validators in `Application/<Plural>/`, plus a Mapperly mapper.
5. Application service (register it in `AddApplication`).
6. Endpoints in `Api/<Plural>/<Plural>Endpoints.cs` and a call to `Map<Plural>()` in `MapApi`.
7. Permission constants in `Api/Security/Security.cs` (`Permissions`) and add them to `Permissions.All`.
8. Unit tests for the service and integration tests for the endpoints.
