# Acme.Orders

Order management API for small retail shops, used by shop staff.

Project stage: prototype / proof of concept. The first resource is `products`, the reference pattern for every later feature.

## Prerequisites

- .NET SDK 10.0.404 or a later 10.0 feature band (pinned in `global.json`).
- Docker with Docker Compose, for the local database and the integration tests (Testcontainers).

## Run locally

1. Copy `.env.example` to `.env` and replace every `<change-me>`.

2. Start the local dependencies (PostgreSQL only).

   ```bash
   docker compose up -d
   ```

3. Store the local connection string in user secrets. Use the same password as in `.env`.

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme_orders;Username=app;Password=<change-me>" --project src/Acme.Orders.Api
   ```

4. Restore the local tools and apply the migrations. This is a separate step: the application never migrates at startup.

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   ```

5. Build and run the API.

   ```bash
   dotnet build
   dotnet run --project src/Acme.Orders.Api
   ```

   The API listens on the URLs in `src/Acme.Orders.Api/Properties/launchSettings.json`. In Development the seeder adds sample products, and Swagger UI is at `/swagger`.

6. Get a development token. The endpoint exists only in Development.

   ```bash
   curl -X POST http://localhost:5033/dev/token -H "Content-Type: application/json" -d "{\"subject\":\"staff-1\",\"permissions\":[\"products:read\",\"products:write\",\"products:delete\"]}"
   ```

   Send it as `Authorization: Bearer <token>`.

## Tests

```bash
dotnet test
```

The integration tests that need a database start a PostgreSQL container with Testcontainers. Without Docker they are reported as skipped.

Coverage report:

```bash
dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

Format and analysis checks:

```bash
dotnet format --verify-no-changes
dotnet build
```

The build treats every warning as an error.

## Configuration

Settings are bound to typed classes and validated at startup. A missing or invalid required value stops startup with a message that names the section and the key. Keys marked secret never go in `appsettings*.json`: use user secrets locally, `.env` for Docker Compose, and AWS Secrets Manager when deployed.

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Authentication:Authority` | Token issuer / OIDC authority | Yes | none (Development: `https://dev.acme-orders.invalid`) |
| `Authentication:Audience` | Expected token audience | Yes | none (Development: `acme-orders-api`) |
| `Database:Provider` | Database provider. Only `PostgreSQL` is wired | Yes | `PostgreSQL` |
| `Database:ConnectionString` | Database connection (secret) | Yes | none |
| `Database:CommandTimeoutSeconds` | Database command timeout, 1 to 600 | Yes | `30` |
| `RateLimit:Permits` | Requests per window per user or IP address | Yes | `100` |
| `RateLimit:WindowSeconds` | Rate limit window, 1 to 3600 | Yes | `60` |
| `Cors:AllowedOrigins` | Allowed browser origins | No | none (Development: `http://localhost:3000`) |
| `Limits:MaxBodyBytes` | Maximum request body size (413 above) | Yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout | Yes | `30` |
| `Shutdown:TimeoutSeconds` | Graceful shutdown timeout, 1 to 300 | Yes | `30` |
| `Worker:IntervalMinutes` | Interval of the idempotency cleanup job | Yes | `60` |
| `Worker:MaxRetries` | Retries of a failed job run, 0 to 10 | Yes | `3` |
| `ExternalReference:BaseUrl` | Base URL of the sample external system | Yes | `https://reference.example.invalid/` |
| `ExternalReference:ApiKey` | Credential of the sample external system (secret) | No | none |
| `Documentation:Enabled` | Swagger UI and OpenAPI document outside Development | No | `false` (Staging: `true`) |
| `Deprecation:Sunset` | Sunset date sent with a deprecated API version | No | none |
| `Secrets:SecretName` | AWS Secrets Manager secret with the deployed settings | Outside Development | none |
| `Secrets:Region` | AWS region of the secret | Outside Development | none |
| `Seed:Enabled` | Run the development seeder (Development only) | No | `true` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP endpoint. Traces and metrics are exported when set | No | none |
| `ASPNETCORE_ENVIRONMENT` | Environment name | No | `Production` |

## Logging

Application code logs only through `ILogger<T>`. Serilog is configured once in `Program.cs`. Outside Development every log entry is one JSON line with these fields:

```json
{"timestamp":"2026-12-02T15:30:00.0000000Z","level":"Information","message":"Starting \"Acme.Orders.Api\" \"1.0.0.0\" in \"Production\"","correlationId":"9f2c4b1e6d7a4f0e8b3c2a1d0e9f8a7b","traceId":"4bf92f3577b34da6a3ce929d0e0e4736","userId":"staff-1","environment":"Production","version":"1.0.0.0"}
```

Passwords, tokens, API keys, emails and phone numbers in logged objects are masked as `***`. Request and response bodies are not logged.

## Project structure

```text
.
|-- .github/
|   |-- dependabot.yml
|   `-- workflows/ci.yml
|-- docs/
|   |-- architecture.md
|   |-- compliance-report.md
|   `-- decisions/
|-- src/
|   |-- Acme.Orders.Api/             Endpoints, pipeline, validation filter, error format, auth wiring, composition root
|   |   |-- Errors/  Http/  Logging/  Middleware/  Products/  Security/  Settings/
|   |-- Acme.Orders.Application/     Use cases, contracts, interfaces, validators, mapper
|   |   |-- Common/  Products/
|   |-- Acme.Orders.Domain/          Entities and business rules, no framework or database reference
|   |   `-- Products/
|   `-- Acme.Orders.Infrastructure/  EF Core, migrations, repositories, HTTP client, worker, secret store
|       |-- Idempotency/  Integrations/  Migrations/  Persistence/  Products/  Secrets/  Workers/
|-- tests/
|   |-- Acme.Orders.UnitTests/
|   `-- Acme.Orders.IntegrationTests/
|-- Acme.Orders.slnx
|-- Directory.Build.props
|-- Directory.Packages.props
|-- Dockerfile
|-- docker-compose.yml
|-- dotnet-tools.json
|-- global.json
`-- migrations.sql
```

### Dependency directions

- Api references Application and Domain. It references Infrastructure only for the composition root in `Program.cs`.
- Infrastructure references Application and Domain.
- Application references Domain.
- Domain references nothing.

### Naming conventions

| Item | Rule | Example |
|---|---|---|
| Project | `Acme.Orders.<Layer>` | `Acme.Orders.Application` |
| Test project | `Acme.Orders.<Kind>Tests` | `Acme.Orders.UnitTests` |
| Module folder | PascalCase, same name in every project | `Products` |
| File | One main type per file, file name equals type name (contract groups share a file) | `ProductService.cs` |
| Endpoint path | kebab-case, plural nouns, no verbs | `/api/v1/products/{id}` |
| Database table | snake_case, plural | `products` |
| Database column | snake_case | `created_at` |

## Reference pattern: products

`products` is the reference pattern. It passes through every layer: `Product` entity, `ProductConfiguration`, migration, `ProductRepository`, requests and validators, `ProductService`, `ProductsEndpoints`, permissions and tests.

To add the next feature:

1. Add the entity in `src/Acme.Orders.Domain/<Modules>/`, based on `BaseEntity`, with its business rules.
2. Add an `IEntityTypeConfiguration<T>` in `src/Acme.Orders.Infrastructure/<Modules>/` with key, required fields, maximum lengths and unique indexes.
3. Add the migration: `dotnet ef migrations add Add<Module> --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api --output-dir Migrations`.
4. Add the repository interface in Application and its implementation in Infrastructure, on `EfRepository<T>`.
5. Add the requests, the response, the Mapperly mapper and the FluentValidation validators in Application.
6. Add the application service and register it in `AddApplication`.
7. Add the endpoints in `src/Acme.Orders.Api/<Modules>/` and call them from `MapApi`.
8. Add the permissions to `Permissions` and use them on the endpoints.
9. Add unit tests for the service and integration tests for every operation.
