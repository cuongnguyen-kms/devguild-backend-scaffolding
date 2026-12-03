# Acme.Orders

Order management API for small retail shops, used by shop staff. It is an ASP.NET Core Web API built with Clean Architecture. The first resource is `products`. It is the reference pattern for every later feature.

## Prerequisites

1. The .NET SDK `10.0.404` (pinned in `global.json`).
2. Docker, for the local PostgreSQL database, the integration tests and the container image.
3. Git.

## Run locally

1. Restore the local tools (they pin `dotnet-ef`):

   ```bash
   dotnet tool restore
   ```

2. Copy `.env.example` to `.env` and replace each `<change-me>`. Docker Compose reads `.env`. `dotnet run` does not.
3. Start the database:

   ```bash
   docker compose up -d
   ```

4. Give the API its connection string as a user secret (use the same password as `POSTGRES_PASSWORD`):

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme-orders;Username=app;Password=<your-password>" --project src/Acme.Orders.Api
   ```

5. Apply the migrations. The application never applies them itself:

   ```bash
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   ```

6. Build and start the API:

   ```bash
   dotnet build
   dotnet run --project src/Acme.Orders.Api --launch-profile http
   ```

   The API listens on `http://localhost:5278`. Liveness is `http://localhost:5278/health/live`, readiness is `http://localhost:5278/health/ready` and the documentation page is `http://localhost:5278/swagger`.

7. In Development, get a token and call the API. The token endpoint exists only in Development. The seeded sample rows belong to the subject `dev-user`:

   ```bash
   curl -s -X POST http://localhost:5278/dev/token -H "Content-Type: application/json" -d "{\"subject\":\"dev-user\",\"permissions\":[\"products:read\",\"products:write\",\"products:delete\"]}"
   curl -s http://localhost:5278/api/v1/products -H "Authorization: Bearer <accessToken>"
   ```

How a setting reaches the service:

| Where the service runs | Secret value | Non-secret value |
|---|---|---|
| `dotnet run` (Development) | user secrets (`dotnet user-secrets set`) | `appsettings.Development.json` |
| `docker compose` | `.env` (read only by `docker compose`) | `docker-compose.yml` |
| deployed environment | the secret store (`Secrets:SecretName`) or an environment variable | `appsettings.<Environment>.json` |

A key that has no default and is not in a place of this table stops the start. The message names the key.

A container started outside Development needs `Authentication__Authority` and a database connection string (`Database__ConnectionString`) as environment variables or from the secret store. The `Production` file names an example secret (`acme-orders/production`, region `eu-west-1`): replace both with your own before the first deployment. To start Production on a developer machine without the cloud, override the secret name on the command line:

```bash
dotnet run --project src/Acme.Orders.Api --no-launch-profile -- --environment Production --Secrets:SecretName=
```

## Tests

```bash
dotnet test
```

The unit tests need nothing else. The integration tests that touch the database start a PostgreSQL container (Testcontainers). When Docker is not available, those tests are skipped with a reason.

Coverage report:

```bash
dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults
.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

Quality checks (CI runs the same):

```bash
dotnet format --verify-no-changes
dotnet build -warnaserror
```

Container image:

```bash
docker build -t acme-orders:<commit-sha> .
```

## Configuration

Defaults live in `src/Acme.Orders.Api/appsettings.json`. A key with an empty default must be supplied (a secret, or an environment value).

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Shutdown:TimeoutSeconds` | Time allowed for in-flight work at shutdown | yes | `30` |
| `Secrets:SecretName` | Name of the AWS Secrets Manager secret to load outside Development. Empty means no store. In `appsettings.Production.json` the value is an example | no | empty (Production file: `acme-orders/production`, example) |
| `Secrets:Region` | AWS region of that secret. Required when `SecretName` is set. In `appsettings.Production.json` the value is an example | no | empty (Production file: `eu-west-1`, example) |
| `Authentication:Authority` | Token issuer (any OIDC provider). Development uses `https://dev-issuer.local/` | yes | empty (Development file: `https://dev-issuer.local/`) |
| `Authentication:Audience` | Expected token audience | yes | `acme-orders-api` |
| `Documentation:Enabled` | Serve the OpenAPI documents and Swagger UI | yes | `true` (Production file: `false`) |
| `Limits:MaxBodyBytes` | Maximum request body size (413 above it) | yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout | yes | `30` |
| `RateLimit:Permits` | Requests allowed per window, per user or per IP address | yes | `100` |
| `RateLimit:WindowSeconds` | Length of the rate limit window | yes | `60` |
| `Cors:AllowedOrigins` | Origins allowed to call the API from a browser | yes | `["https://app.example.com"]` (Development: `["http://localhost:3000"]`) |
| `Database:Provider` | Database provider. Only `PostgreSQL` is wired | yes | `PostgreSQL` |
| `Database:ConnectionString` | Connection string (a secret) | yes | empty |
| `Database:CommandTimeoutSeconds` | Database command timeout | yes | `30` |
| `Seed:Enabled` | Run the development seeder (Development only) | no | `true` |
| `Worker:IntervalSeconds` | Seconds between runs of the sample background job | yes | `300` |
| `Worker:MaxRetries` | Attempts per run of the sample job | yes | `3` |
| `ExternalReference:BaseUrl` | Base URL of the sample external system | yes | `https://reference.example.com/` |
| `ExternalReference:TimeoutSeconds` | Timeout of one call to the external system | yes | `10` |
| `ExternalReference:ApiKey` | Key for the external system (a secret) | no | not set |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP endpoint for traces and metrics. Without a value no exporter is added | no | not set |
| `Serilog:MinimumLevel:Default` | Default log level | no | `Information` (Development: `Debug`) |
| `AllowedHosts` | Host filtering of the web server | no | `*` |

Secret keys (placeholders in `.env.example`): `POSTGRES_PASSWORD`, `Authentication__Authority`, `Database__ConnectionString`, `ExternalReference__ApiKey`.

## Project structure

```text
Acme.Orders.slnx
global.json
Directory.Build.props
Directory.Packages.props
dotnet-tools.json
.editorconfig  .gitattributes  .gitignore  .dockerignore  .env.example
coverlet.runsettings
docker-compose.yml
Dockerfile
README.md
.github/
  dependabot.yml
  workflows/ci.yml
docs/
  architecture.md
  choices.md
  decisions/ (adr-001-clean-architecture.md, adr-002-single-solution-layout.md, adr-003-postgresql-with-ef-core.md, adr-004-jwt-bearer-and-permission-policies.md, adr-005-envelope-and-problem-details.md)
src/
  Acme.Orders.Domain/
    Common/BaseEntity.cs, DomainException.cs
    Products/Product.cs
  Acme.Orders.Application/
    ApplicationAssemblyMarker.cs, DependencyInjection.cs
    Common/ (Abstractions, DevelopmentUsers, Exceptions, IdempotencyContracts, IExternalReferenceClient, IRepository, IWorkerJob, Paging, Permissions)
    Products/ (IProductRepository, IProductService, ProductContracts, ProductMapper, ProductService, ProductValidators)
  Acme.Orders.Infrastructure/
    DependencyInjection.cs
    ExternalReference/ (CorrelationForwardingHandler, ExternalReferenceClient)
    Idempotency/ (EfIdempotencyStore, IdempotencyRecordConfiguration, IdempotencyRecordEntity)
    Migrations/ (<timestamp>_InitialCreate, <timestamp>_AddIdempotencyRecords, <timestamp>_AddProduct, each with a .Designer.cs file, and AppDbContextModelSnapshot)
    Persistence/ (AppDbContext, BaseEntityMapping, EfRepository)
    Products/ (ProductConfiguration, ProductRepository)
    Secrets/SecretStoreExtensions.cs
    Seeding/DevelopmentDataSeeder.cs
    Settings/ (DatabaseSettings, ExternalReferenceSettings, WorkerSettings)
    Workers/ (SampleJob, SampleJobWorker)
  Acme.Orders.Api/
    Program.cs, DependencyInjection.cs, ApiPipeline.cs
    appsettings.json, appsettings.Development.json, appsettings.Staging.json, appsettings.Production.json
    Properties/launchSettings.json
    Auth/ (DevTokenEndpoints, DevTokenRequest, DevTokenService)
    Health/ReadinessWriter.cs
    Http/ (CorrelationMiddleware, EnvelopeResult, GlobalExceptionHandler, HttpCorrelationContext, HttpCurrentUser, IdempotencyFilter, IdempotentMetadata, RequestBufferingMiddleware, SecurityHeadersMiddleware, StoredResponseResult, SuccessEnvelopeFilter, ValidationFilter)
    Logging/ (JsonLogFormatter, LoggingExtensions, RequestContextEnricher, SensitiveDataDestructuringPolicy, StartupLog)
    Products/ProductsEndpoints.cs
    Secrets/DeployedSecretsExtensions.cs
    Seeding/SeedingExtensions.cs
    Settings/ (AuthenticationSettings, CorsSettings, DocumentationSettings, LimitsSettings, RateLimitSettings, SecretsSettings, ShutdownSettings)
tests/
  Acme.Orders.UnitTests/
    Products/ (ProductServiceTests, ProductValidatorTests)
  Acme.Orders.IntegrationTests/
    AssemblyInfo.cs
    AuthenticationTests, ExternalReferenceClientTests, HealthTests, IdempotencyTests, LoggingTests, MigrationsTests, OpenApiTests, PipelineTests, WorkerTests
    Products/ProductEndpointTests.cs
    Support/ (ApiFactory, Docker, DockerFactAttribute, FakeExternalReferenceClient, PostgresApiFactory, TestClient)
```

Each project also holds a `packages.lock.json` file.

## Dependency direction

| Layer | May reference |
|---|---|
| Api | Application, Domain. Infrastructure for the composition root only (`Program.cs` calls `AddInfrastructure`). No other Api file uses an Infrastructure type |
| Infrastructure | Application, Domain |
| Application | Domain |
| Domain | nothing (no framework package, no database package) |

There is one composition root: `src/Acme.Orders.Api/Program.cs`. It calls one registration method per layer (`AddApplication`, `AddInfrastructure`, `AddApi`) and registers no individual service. Cloud SDKs (the AWS secret store loader) exist only in Infrastructure. See `docs/architecture.md` and `docs/decisions/`.

## Naming conventions

| Item | Rule | Example |
|---|---|---|
| Project | `Acme.Orders.<Layer>` | `Acme.Orders.Application` |
| Test project | `Acme.Orders.<Kind>Tests` | `Acme.Orders.UnitTests` |
| File | One main type per file, file name equals the type name. Small related types are grouped in the files named in the file map | `ProductService.cs` |
| Class | PascalCase, interfaces start with `I` | `IProductRepository` |
| Module folder | PascalCase plural, the same in every project | `Products` |
| Endpoint path | kebab-case, plural nouns, no verbs, versioned in the path | `/api/v1/products/{id}` |
| Database table | snake_case, plural | `products` |
| Database column | snake_case | `created_at` |
| Permission | `<resource>:<action>` | `products:read` |

## Sample log line

Outside Development, logs are JSON with these eight fields. A field the event does not have is `null`.

```json
{"timestamp":"2026-12-03T04:11:56.7937963Z","level":"Warning","message":"Request rejected with status 404 (\u0022NotFoundException\u0022)","correlationId":"c-7f3a9e","traceId":"4bf92f3577b34da6a3ce929d0e0e4736","userId":"dev-user","environment":"Production","version":"1.0.0.0"}
```

## Reference pattern

`products` is the reference pattern. To add the next feature, copy its steps:

1. Entity in `Domain/<Modules>` (inherit `BaseEntity`, keep setters private, enforce rules in methods).
2. Entity configuration in `Infrastructure/<Modules>` (snake_case names, keys, lengths, unique indexes), then a migration (`dotnet ef migrations add Add<Module>`).
3. Repository interface in `Application/<Modules>` and its class in `Infrastructure/<Modules>`, built on `EfRepository<T>`.
4. Requests, response and a Mapperly mapper in `Application/<Modules>`.
5. Validators (FluentValidation) for every request.
6. Application service with the five operations. It checks ownership and returns 404 for another user's resource.
7. Endpoints in `Api/<Modules>` on a versioned route group, with the envelope filter and one permission per operation. Add the permission constants and register their policies.
8. Unit tests for the service and validators, integration tests for the endpoints (status codes, `Location`, 400, 401, 403, 404, 409).

The OpenAPI document shows the body of each operation without the success envelope (`{ "data": ..., "meta": ... }`). The envelope is the same for every operation and is described in `docs/decisions/adr-005-envelope-and-problem-details.md`.
