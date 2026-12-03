# Stack Profile: C# / ASP.NET Core

This folder is the .NET implementation of the language-neutral specs in `../specs/`. It applies when `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`. Only the stack folders may name .NET specifics.

## Rules

1. Read the matching spec in `../specs/` first, then the spec of the same number in this folder.
2. Read `file-map.md` in this folder with this file. It lists every file of the baseline project with its exact path. Create no file that the map does not list, except build output. When a spec and the map differ on a path, use the map.
3. Follow the layers and folders of the spec. `<Root>` comes from `P02`. `<Module>` is the first module in `A02`.
4. Use the library or tool in the table below for each choice. If the user chose another option, ask the user for the replacement before scaffolding.

## Library and tool for each default choice

| Choice | Default answer | Library or tool in this stack |
|---|---|---|
| `L01` | C# / .NET | C# on the .NET SDK |
| `L02` | Current LTS | Current LTS SDK, pinned in `global.json` |
| `L03` | ASP.NET Core Web API | ASP.NET Core Web API |
| `L04` | Strict (nullable / strict types + warnings as errors) | `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in `Directory.Build.props` |
| `A03` | Source-generated mapper (Mapperly / MapStruct) | Mapperly |
| `API02` | URL path (/api/v1) | Asp.Versioning with the URL segment reader (`Asp.Versioning.Mvc.ApiExplorer`) |
| `API03` | Standard envelope (data + meta) | Endpoint result filter that wraps JSON success bodies |
| `API04` | ProblemDetails (RFC 9457) | ASP.NET Core `ProblemDetails` with an exception handler |
| `API05` | OpenAPI + Swagger UI | ASP.NET Core OpenAPI document generation (`Microsoft.AspNetCore.OpenApi`) with Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`) |
| `API07.RATE` | Yes | ASP.NET Core rate limiting middleware |
| `API07.CORS` | Yes | ASP.NET Core CORS middleware with an origin list from configuration |
| `API06` | FluentValidation | FluentValidation |
| `D02` | ORM (EF Core / JPA / Prisma / SQLAlchemy) | EF Core |
| `D03` | ORM migrations | EF Core migrations |
| `D04` | UUID v7 | `Guid.CreateVersion7()` |
| `D07` | Optimistic (row version / ETag) | EF Core row version token (`IsRowVersion`) with `If-Match` |
| `D01` | Provider-neutral (PostgreSQL by default) | EF Core with the Npgsql provider by default |
| `I01` | Pluggable JWT / OIDC (provider chosen per deployment) | ASP.NET Core JWT bearer authentication |
| `B01` | In-process worker (hosted service) | `BackgroundService` hosted service |
| `B03` | Sample HTTP client integration | Typed `HttpClient` with the standard resilience handler |
| `O01` | Serilog | Serilog behind `ILogger<T>` |
| `O02` | OpenTelemetry (OTLP) | OpenTelemetry .NET SDK with the OTLP exporter |
| `O04` | Liveness + readiness | ASP.NET Core health checks |
| `T01` | xUnit | xUnit |
| `T02` | NSubstitute | NSubstitute |
| `T03` | Testcontainers | Testcontainers for .NET |
| `T05` | Coverage report | Coverlet data collector and ReportGenerator |
| `T06` | dotnet format | `dotnet format` with `.editorconfig` |
| `T07` | Roslyn analyzers | Roslyn analyzers (`AnalysisLevel` latest-recommended) |
| `SEC03` | AWS Secrets Manager | AWS Secrets Manager configuration provider |
| `DEV01` | Docker Compose | Docker Compose, with `dotnet run` for the API |
| `DEV02` | User secrets + git-ignored .env | .NET user secrets and a git-ignored `.env` file |
| `DEV03` | Dockerfile (multi-stage) | Multi-stage Dockerfile on the .NET SDK and ASP.NET runtime images |

## Specs in this folder

| Spec | File |
|---|---|
| File map | `file-map.md` (read it with this file) |
| SPEC-001 | `spec-001-repository-and-solution.md` |
| SPEC-002 | `spec-002-service.md` |
| SPEC-003 | `spec-003-cross-cutting-concerns.md` |
| SPEC-004 | `spec-004-data-access.md` |
| SPEC-005 | `spec-005-sample-resource.md` |
| SPEC-006 | `spec-006-verification-and-report.md` |
