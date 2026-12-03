# Acme.Orders

Order management API for small retail shops, used by shop staff. ASP.NET Core Web API on .NET, Clean Architecture, PostgreSQL. The project stage is "Prototype / proof of concept" and the data sensitivity is "Internal".

## Prerequisites

1. .NET SDK `10.0.404` (pinned in `global.json`, with roll-forward to a later feature band).
2. Docker, to run the local database with `docker compose` and to run the integration tests that use a PostgreSQL container (Testcontainers). Without Docker those tests are skipped.
3. Git.

## Run locally

1. Restore the tools and packages.

   ```bash
   dotnet tool restore
   dotnet restore
   ```

2. Create `.env` from `.env.example` and replace each `<change-me>`. `.env` is ignored by git. Only `docker compose` reads it.

   ```bash
   cp .env.example .env
   ```

3. Start the database.

   ```bash
   docker compose up -d
   ```

4. Give the API its database connection string as a user secret (the same password as `POSTGRES_PASSWORD` in `.env`).

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme-orders;Username=app;Password=<your-password>" --project src/Acme.Orders.Api
   ```

5. Apply the migrations. This is a separate step. The API never applies them at startup.

   ```bash
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   ```

6. Build and start the API. The `http` profile in `src/Acme.Orders.Api/Properties/launchSettings.json` listens on `http://localhost:5280`.

   ```bash
   dotnet build
   dotnet run --project src/Acme.Orders.Api --launch-profile http
   ```

7. Check it.

   ```bash
   curl http://localhost:5280/health/live
   curl http://localhost:5280/health/ready
   ```

   Open `http://localhost:5280/swagger` for the API documentation page. In Development, get a token and call the API:

   ```bash
   curl -X POST http://localhost:5280/dev/token -H "Content-Type: application/json" -d '{"subject":"dev-user","permissions":["products:read","products:write","products:delete"]}'
   curl http://localhost:5280/api/v1/products -H "Authorization: Bearer <accessToken>"
   ```

   The seeder adds three sample products for the subject `dev-user` when the service starts in Development and the database is reachable.

### Where a setting comes from

| Where the service runs | Secret value | Non-secret value |
|---|---|---|
| `dotnet run` (Development) | user secrets (`dotnet user-secrets set`) | `appsettings.Development.json` |
| `docker compose` | `.env` (read only by `docker compose`) | `docker-compose.yml` |
| deployed environment | the secret store (AWS Secrets Manager) or an environment variable | `appsettings.<Environment>.json` |

`dotnet run` does not read `.env`. A required key with no value stops the start with a message that names the key (for example `The ConnectionString field is required`).

To start the Production environment on a developer machine, override the secret name with an empty value on the command line (an empty environment variable is dropped on Windows), and supply the other required values:

```bash
dotnet run --project src/Acme.Orders.Api --no-launch-profile -- --environment Production --Secrets:SecretName= --Authentication:Authority=https://issuer.example.com/
```

## Tests

```bash
dotnet test
```

Unit tests run anywhere. Integration tests that need PostgreSQL start a container and are skipped, with the reason, when Docker is not available.

Coverage report (needs the unit and the integration tests in one run):

```bash
dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults
.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

Format check and build, as CI runs them:

```bash
dotnet format --verify-no-changes
dotnet build -warnaserror
```

## Configuration

Settings live in `src/Acme.Orders.Api/appsettings.json`. Environment files override them. A settings class holds no default values. The default is in the file.

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Authentication:Authority` | Token issuer (OIDC authority). | Yes, outside Development | empty in the base file. Development: `https://dev-issuer.local/` (a placeholder, no network call). Production: supplied by the deployment (`Authentication__Authority` or the secret store). |
| `Authentication:Audience` | Expected token audience. | Yes | `acme-orders-api` |
| `Documentation:Enabled` | Serves the OpenAPI document and Swagger UI. | Yes | `true`. Production: `false`. |
| `Secrets:SecretName` | Name of the AWS Secrets Manager secret. Empty means no secret store. | No | empty. Production: `acme-orders/production` (example value, replace it before the first deployment). |
| `Secrets:Region` | AWS region of that secret. Required when `SecretName` is set. | No | empty. Production: `eu-west-1` (example value, replace it before the first deployment). |
| `Shutdown:TimeoutSeconds` | Time the host waits for in-flight work on shutdown. | Yes | `30` |
| `Limits:MaxBodyBytes` | Largest request body (413 above it). | Yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout. | Yes | `30` |
| `RateLimit:Permits` | Requests allowed per window, per user (per address when anonymous). | Yes | `100` |
| `RateLimit:WindowSeconds` | Length of the rate limit window. | Yes | `60` |
| `Cors:AllowedOrigins` | Origins allowed to call the API from a browser. | Yes | `["https://app.example.com"]` |
| `Database:Provider` | Database provider. Only `PostgreSQL` is built in. | Yes | `PostgreSQL` |
| `Database:ConnectionString` | Connection string. A secret. | Yes | empty. Set it as a user secret, an environment variable `Database__ConnectionString`, or in the secret store. |
| `Database:CommandTimeoutSeconds` | Database command timeout. | Yes | `30` |
| `Worker:IntervalSeconds` | Seconds between runs of the sample job. | Yes | `3600` |
| `Worker:MaxRetries` | Attempts per run of the sample job. | Yes | `3` |
| `ExternalReference:BaseUrl` | Base URL of the sample external system. | Yes | `https://reference.example.com/` (placeholder) |
| `ExternalReference:TimeoutSeconds` | Timeout of one call to the external system. | Yes | `10` |
| `ExternalReference:RetryCount` | Retries of a failed safe call (GET). | Yes | `2` |
| `Seed:Enabled` | Runs the development seeder at startup in Development. | No | `true` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP endpoint. With no value, no exporter is added. | No | not set |

Secret keys (placeholders are in `.env.example`): `POSTGRES_PASSWORD`, `Database__ConnectionString`, `Authentication__Authority`. Use a double underscore in `.env` keys for the section separator.

## Project structure

```text
Acme.Orders.slnx
global.json                 pins the SDK
Directory.Build.props       shared build properties (nullable, warnings as errors, lock files)
Directory.Packages.props    central package versions
dotnet-tools.json           pins dotnet-ef
coverlet.runsettings        coverage settings (excludes migrations)
docker-compose.yml          local PostgreSQL
Dockerfile, .dockerignore   container image
.editorconfig, .gitattributes, .gitignore, .env.example
.github/
  dependabot.yml
  workflows/ci.yml
docs/
  architecture.md
  choices.md                the effective answer for every choice
  compliance-report.md
  decisions/                adr-001 to adr-005
src/
  Acme.Orders.Domain/               entities and business rules, no dependencies
    Common/                         BaseEntity, DomainException
    Products/                       Product
  Acme.Orders.Application/          use cases and interfaces, depends on Domain
    Common/                         shared interfaces, exceptions, paging, permissions
    Products/                       contracts, validators, mapper, repository and service
  Acme.Orders.Infrastructure/       persistence and external systems, depends on Application and Domain
    Persistence/                    AppDbContext, EfRepository, base entity mapping
    Products/                       entity configuration, repository
    Idempotency/                    idempotency store
    Migrations/                     EF Core migrations
    Seeding/                        development seeder
    Workers/                        sample job and its hosted service
    ExternalReference/              typed HTTP client, correlation forwarding
    Secrets/                        AWS Secrets Manager loading
    Settings/                       database, worker and external client settings
  Acme.Orders.Api/                  endpoints and composition root, depends on Application and Domain
    Program.cs                      composition root
    DependencyInjection.cs          AddApi
    ApiPipeline.cs                  UseApi and MapApi
    Auth/                           development token endpoint
    Health/                         readiness output
    Http/                           middleware, filters, error handler, envelope
    Logging/                        Serilog setup, JSON formatter, masking
    Products/                       product endpoints
    Secrets/, Seeding/, Settings/   startup helpers and settings classes
tests/
  Acme.Orders.UnitTests/            service and validator tests
  Acme.Orders.IntegrationTests/     pipeline, authentication, health, OpenAPI, logging, worker, client and endpoint tests
    Support/                        test factories and helpers
```

Dependency directions (checked in review and by the project references):

1. Api references Application and Domain, and Infrastructure for the composition root only.
2. Infrastructure references Application and Domain.
3. Application references Domain.
4. Domain references nothing, no package and no project.

## Naming conventions

| Item | Rule | Example |
|---|---|---|
| Project | `Acme.Orders.<Layer>` | `Acme.Orders.Application` |
| Test project | `Acme.Orders.<Kind>Tests` | `Acme.Orders.UnitTests` |
| File | One main type per file, named after the type | `ProductService.cs` |
| Entity | PascalCase, singular | `Product` |
| Module folder | PascalCase, plural, the same in every project | `Products` |
| Interface | Starts with `I` | `IProductRepository` |
| Endpoint path | kebab-case, plural nouns, no verbs | `/api/v1/products/{id}` |
| Database table | snake_case, plural | `products` |
| Database column | snake_case | `created_at` |
| Test method | Underscores allowed in tests only | `Create_returns_response_when_request_is_valid` |

## Sample log line

Outside Development the service writes one JSON object per line with these eight fields: `timestamp`, `level`, `message`, `correlationId`, `traceId`, `userId`, `environment` and `version`. A field the event does not have is `null`.

```json
{"timestamp":"2026-12-03T05:07:54.1246603Z","level":"Information","message":"Product 190 created","correlationId":"c-1","traceId":"t-1","userId":"user-1","environment":"Production","version":"1.0.0.0"}
```

Passwords, tokens, `Authorization` values and personal data fields (email, phone, card number, IBAN) are masked as `***` when an object of this solution is logged. Request and response bodies are not logged.

## Reference pattern

`Product` is the reference pattern for every new feature. It goes through every layer: entity, repository, service, endpoints and tests. The OpenAPI document shows the payload type of each operation, not the success envelope (`{ "data": ..., "meta": ... }`), which is the same for every operation.

Steps to add the next feature (for example `Orders`):

1. Entity: add `src/Acme.Orders.Domain/Orders/Order.cs` that inherits `BaseEntity`, with a private setter on each field, a factory method and one method per business rule.
2. Configuration: add `OrderConfiguration` in `src/Acme.Orders.Infrastructure/Orders/` (table name, key, `IsRequired`, `HasMaxLength`, unique indexes) and call `MapBase()`.
3. Migration: create it with `dotnet ef migrations add AddOrder --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api --output-dir Migrations`, with `Database__ConnectionString` set to any placeholder value in the same command.
4. Repository: add `IOrderRepository` in Application and `OrderRepository` in Infrastructure, built on `IRepository<T>` and `EfRepository<T>`. Register it in `AddInfrastructure`.
5. Requests and validators: add the request and response records, the sort allow-list and the FluentValidation validators in `src/Acme.Orders.Application/Orders/`, and a Mapperly mapper.
6. Service: add `IOrderService` and `OrderService` in Application. Register the service in `AddApplication`.
7. Endpoints: add `OrdersEndpoints.cs` in `src/Acme.Orders.Api/Orders/` with a versioned group, and call `MapOrders()` from `MapApi`.
8. Permissions: add the constants to `Permissions` and one policy each in `AddApi`.
9. Tests: add unit tests for the service and validators, and integration tests for the five operations, 400, 401, 403, 404 and 409.
