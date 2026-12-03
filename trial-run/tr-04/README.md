# Acme.Orders

Order management API for small retail shops, used by shop staff.

- Stage: prototype / proof of concept. Data sensitivity: internal.
- Stack: C# on .NET (ASP.NET Core Web API), Clean Architecture, PostgreSQL.

## Prerequisites

- .NET SDK `10.0.404` (pinned in `global.json`, roll-forward `latestFeature`).
- Docker, for the local PostgreSQL database (`docker compose`) and for the integration tests that use a database container.

## Run locally

1. Copy `.env.example` to `.env` and replace every `<change-me>` with a local value. `.env` is git-ignored.
2. Start the database: `docker compose up -d`
3. Store the connection string as a user secret (the value must match `.env`):

   ```bash
   dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=acme-orders;Username=app;Password=<change-me>" --project src/Acme.Orders.Api
   dotnet user-secrets set "Authentication:Authority" "https://dev-issuer.local/" --project src/Acme.Orders.Api
   ```

4. Build and run:

   ```bash
   dotnet build
   dotnet ef database update --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api
   dotnet run --project src/Acme.Orders.Api --launch-profile http
   ```

   The `http` profile listens on `http://localhost:5098` (see `src/Acme.Orders.Api/Properties/launchSettings.json`).

5. Check it: `GET /health/live` returns 200. `GET /health/ready` returns 200 when the database answers. Swagger UI is at `/swagger`.
6. In Development, get a token for a user: `POST /dev/token` with `{"subject":"dev-user","permissions":["products:read","products:write","products:delete"]}`. The seeded sample products belong to the user `dev-user`. Send the token as `Authorization: Bearer <token>`.

Migrations are applied by a separate step (the `dotnet ef database update` command above). The application never applies them at startup.

## Tests

```bash
dotnet test
```

Tests that need a PostgreSQL container are skipped when Docker is not available.

Coverage over the full suite:

```bash
dotnet tool install dotnet-reportgenerator-globaltool --tool-path .tools
dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults
.tools/reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

## Configuration

Defaults live in `src/Acme.Orders.Api/appsettings.json`. Environment variables use a double underscore for the section separator (`Database__ConnectionString`). Secrets come from user secrets or `.env` locally and from AWS Secrets Manager when deployed.

| Key | Purpose | Required | Default |
|---|---|---|---|
| `Authentication:Authority` | Token issuer (OIDC authority) | yes | empty (no safe default; Development sets a local value) |
| `Authentication:Audience` | Expected token audience | yes | `acme-orders-api` |
| `Limits:MaxBodyBytes` | Largest request body (413 above it) | yes | `1048576` |
| `Limits:TimeoutSeconds` | Request timeout | yes | `30` |
| `RateLimit:Permits` | Requests allowed per window and user or address | yes | `100` |
| `RateLimit:WindowSeconds` | Rate limit window | yes | `60` |
| `Cors:AllowedOrigins` | Origins allowed to call from a browser | yes | `["https://localhost:5001"]` |
| `Documentation:Enabled` | Serve Swagger UI and the OpenAPI document (false in Production) | yes | `true` |
| `Shutdown:TimeoutSeconds` | Time allowed for in-flight work on shutdown | yes | `30` |
| `Secrets:SecretName` | AWS Secrets Manager secret to read outside Development (empty means none) | no | empty |
| `Secrets:Region` | AWS region of that secret | when `SecretName` is set | empty |
| `Database:Provider` | Database provider (`PostgreSQL`) | yes | `PostgreSQL` |
| `Database:ConnectionString` | Database connection string (secret) | yes | empty (no safe default) |
| `Database:CommandTimeoutSeconds` | Database command timeout | yes | `30` |
| `Worker:IntervalSeconds` | Time between background job runs | yes | `300` |
| `Worker:MaxRetries` | Retries of a failed job run | yes | `2` |
| `ExternalReference:BaseUrl` | Base URL of the external reference service | yes | `https://reference.example.invalid/` |
| `ExternalReference:TimeoutSeconds` | Timeout of calls to that service | yes | `10` |
| `Seed:Enabled` | Run the development seeder (Development only) | no | `true` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP endpoint for traces and metrics (empty means no exporter) | no | empty |

Secret keys in `.env.example`: `POSTGRES_PASSWORD`, `Database__ConnectionString`, `Authentication__Authority`.

## Project structure

```text
Acme.Orders.slnx
global.json
dotnet-tools.json
Directory.Build.props
Directory.Packages.props
coverlet.runsettings
docker-compose.yml
Dockerfile
.dockerignore
.editorconfig
.env.example
.gitattributes
.gitignore
README.md
.github/
  dependabot.yml
  workflows/ci.yml
docs/
  architecture.md
  choices.md
  compliance-report.md
  decisions/
src/
  Acme.Orders.Api/             composition root, endpoints, pipeline, settings
  Acme.Orders.Application/     use cases, interfaces, request and response types
  Acme.Orders.Domain/          entities and business rules
  Acme.Orders.Infrastructure/  EF Core, repositories, migrations, worker, HTTP client, secret store
tests/
  Acme.Orders.UnitTests/
  Acme.Orders.IntegrationTests/
```

Dependency direction: Api references Application, Domain and (composition root only) Infrastructure. Infrastructure references Application and Domain. Application references Domain. Domain references nothing, and no framework or database package.

## Naming conventions

- Projects: `Acme.Orders.<Layer>`. Test projects: `Acme.Orders.<Kind>Tests`.
- One main type per file, and the file name equals the type name, except that small related types (exceptions, settings classes, request and response contracts) share one file.
- Entity type: singular PascalCase (`Product`).
- Endpoints: kebab-case plural nouns, no verbs: `/api/v1/products/{id}`.
- Database tables: snake_case plural (`products`). Columns: snake_case (`created_at`).

## Sample log line

Outside Development, logs are JSON with these eight fields:

```json
{"timestamp":"2026-12-02T18:43:03.0662496Z","level":"Warning","message":"Failed to determine the https port for redirect.","correlationId":"demo-123","traceId":"f3ba42207b281b131f1b066996f326ca","userId":null,"environment":"Staging","version":"1.0.0.0"}
```

A field the event does not have is `null`. Passwords, tokens and personal data fields are masked (`***`).

## Reference pattern

The `products` resource is the reference pattern for every new feature. To add the next feature, copy it in this order:

1. Entity in `src/Acme.Orders.Domain/<Modules>/`.
2. Entity configuration in `src/Acme.Orders.Infrastructure/<Modules>/`, and a migration (`dotnet ef migrations add Add<Module> --project src/Acme.Orders.Infrastructure --startup-project src/Acme.Orders.Api --output-dir Migrations`).
3. Repository interface in Application and its implementation in Infrastructure.
4. Request and response types, validators and mapper in `src/Acme.Orders.Application/<Modules>/`.
5. Application service, registered in `AddApplication`.
6. Endpoints in `src/Acme.Orders.Api/<Modules>/`, mapped from `UseApi`.
7. Permissions in `Permissions` and one policy each in `AddApi`.
8. Unit tests and integration tests.
