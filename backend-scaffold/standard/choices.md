# Project Choices

This file lists every choice a team makes before a backend is scaffolded. Each choice has an ID. Other documents cite a choice as `<ID> = "<option>"`, for example `A01 = "Clean Architecture"`.

## Rules

1. Record an effective answer for every choice before scaffolding starts. Write them in `docs/choices.md` in the new project, in one table with the columns ID, Answer and Source (`user` or `default`). Write one row per choice that has an answer of its own. Every later pass reads its answers from this file.
2. Use the default when the user gives no answer.
3. For a choice with no default, stop and ask the user. Do not guess.
4. A group row (API07, T04) has no answer of its own. Answer each sub-choice below it (`API07.PAG`, `T04.UNIT`, and so on).
5. Free-text choices accept any text. Other choices accept one of the listed options.
6. When the effective answer is "Other" or "Recommend for me", ask the user for the detail before scaffolding.

## Count

1. The table below has 66 rows.
2. Two rows are group rows (API07, T04). They have no answer of their own.
3. The other 64 rows each have one answer. `docs/choices.md` therefore holds 64 answer rows.
4. Five of the 64 have no default (P01, P02, P03, A02, SEC02). The user answers these.
5. IDs are not consecutive. There is no SEC01. Use the IDs as listed.

## Columns

| Column | Meaning |
|---|---|
| ID | Stable identifier of the choice. |
| Category | Group of the choice. |
| Question | What to ask the user. |
| Options | Allowed answers, separated by `; `. |
| Default | Answer used when the user gives none. `none (ask)` means the user must answer. |
| Priority | Required or Optional. |

## Choices

| ID | Category | Question | Options | Default | Priority |
|---|---|---|---|---|---|
| `P01` | Project | Describe the product, domain and main users | Free text | none (ask) | Required |
| `P02` | Project | Solution / root package name (e.g. Acme.Orders, com.acme.orders) | Free text | none (ask) | Required |
| `P03` | Project | Project stage | Prototype / proof of concept; MVP; Production launch; Mature production system; Migration / modernization | none (ask) | Required |
| `P04` | Project | Expected scale | Small / uncertain; Moderate; High traffic; Very high / global; Recommend for me | Small / uncertain | Required |
| `L01` | Language & runtime | Programming language | C# / .NET; Java; Kotlin; TypeScript / Node.js; Python; Go; Other | C# / .NET | Required |
| `L02` | Language & runtime | Runtime version | Current LTS; Current non-LTS release; Specific version (Notes) | Current LTS | Required |
| `L03` | Language & runtime | Web framework | ASP.NET Core Web API; Spring Boot; Quarkus; NestJS; Express / Fastify; FastAPI; Django REST Framework; Gin / Echo / chi; Other | ASP.NET Core Web API | Required |
| `L04` | Language & runtime | Compiler strictness | Strict (nullable / strict types + warnings as errors); Default compiler settings | Strict (nullable / strict types + warnings as errors) | Required |
| `A01` | Architecture | Application architecture | Layered architecture; Clean Architecture; Modular monolith; Vertical slice; Microservices; Recommend for me | Layered architecture | Required |
| `A02` | Architecture | Modules / main resources to scaffold (comma separated; the first gets the sample CRUD) | Free text | none (ask) | Required |
| `A03` | Architecture | Object mapping between layers | Manual mapping; Source-generated mapper (Mapperly / MapStruct); Reflection-based mapper (AutoMapper / ModelMapper); Recommend for me | Source-generated mapper (Mapperly / MapStruct) | Required |
| `API01` | API | API style | REST; GraphQL; gRPC; REST + gRPC; Other | REST | Required |
| `API02` | API | API versioning | URL path (/api/v1); Header; Query parameter; Media type | URL path (/api/v1) | Required |
| `API09` | API | API definition approach | Code-first (OpenAPI generated from code); Contract-first (OpenAPI spec written first); Recommend for me | Code-first (OpenAPI generated from code) | Required |
| `API10` | API | URL naming style | kebab-case; camelCase; snake_case | kebab-case | Required |
| `API03` | API | Success response format | Standard envelope (data + meta); Plain resource body; Existing contract | Standard envelope (data + meta) | Required |
| `API04` | API | Error response format | ProblemDetails (RFC 9457); Custom error envelope; Existing contract | ProblemDetails (RFC 9457) | Required |
| `API05` | API | API documentation | OpenAPI + Swagger UI; OpenAPI + Scalar / ReDoc; OpenAPI + generated clients | OpenAPI + Swagger UI | Required |
| `API06` | API | Request validation library | Framework built-in validation; FluentValidation; Bean Validation (Jakarta); class-validator / Zod; Pydantic; Other | FluentValidation | Required |
| `API07` | API | Cross-cutting API features | Answer Yes / No for each option below | n/a (group, answer each sub-choice) | Required |
| `API07.PAG` | API | Pagination | Yes; No | Yes | Required |
| `API07.FLT` | API | Filtering & sorting | Yes; No | Yes | Required |
| `API07.IDEM` | API | Idempotency keys for high-impact operations (payment / booking) | Yes; No | Yes | Required |
| `API07.RATE` | API | Rate limiting | Yes; No | Yes | Required |
| `API07.CORS` | API | CORS for browser clients | Yes; No | Yes | Required |
| `API08` | API | Pagination style | Offset (page / pageSize); Cursor / keyset; Both | Offset (page / pageSize) | Optional |
| `D01` | Data | Database | Provider-neutral (PostgreSQL by default); PostgreSQL; SQL Server; MySQL / MariaDB; MongoDB; DynamoDB; Other; Recommend for me | Provider-neutral (PostgreSQL by default) | Required |
| `D02` | Data | Data access | ORM (EF Core / JPA / Prisma / SQLAlchemy); SQL-first (Dapper / jOOQ / sqlc); ORM for writes + SQL-first for reads; Document DB SDK; Other | ORM (EF Core / JPA / Prisma / SQLAlchemy) | Required |
| `D03` | Data | Schema migrations | ORM migrations; Versioned SQL (Flyway / Liquibase / DbUp); Other | ORM migrations | Required |
| `D04` | Data | Entity ID strategy | UUID v7; UUID v4; ULID; Integer identity | UUID v7 | Required |
| `D05` | Data | Delete strategy | Hard delete; Soft delete; Per entity | Hard delete | Required |
| `D06` | Data | Audit columns | CreatedAt/By + UpdatedAt/By; Timestamps only; None | CreatedAt/By + UpdatedAt/By | Required |
| `D07` | Data | Concurrency control | Optimistic (row version / ETag); Pessimistic locking; Not needed | Optimistic (row version / ETag) | Required |
| `I01` | Identity & access | Authentication | Pluggable JWT / OIDC (provider chosen per deployment); Built-in user store (ASP.NET Identity / Spring Security); AWS Cognito; Keycloak; Auth0; Microsoft Entra ID; No user login | Pluggable JWT / OIDC (provider chosen per deployment) | Required |
| `I02` | Identity & access | Authorization model | Role-based; Permission / policy-based; Resource-based; Combination; None (public API) | Permission / policy-based | Required |
| `I03` | Identity & access | Service-to-service authentication | OAuth2 client credentials; API keys; mTLS; Not needed | Not needed | Optional |
| `I04` | Identity & access | Multi-tenancy | No; Shared database + tenant column; Schema per tenant; Database per tenant | No | Required |
| `B01` | Background work & integrations | Background worker | In-process worker (hosted service); Scheduler library (Hangfire / Quartz); Queue + worker; None | In-process worker (hosted service) | Required |
| `B02` | Background work & integrations | Queue / messaging adapter | None; AWS SQS / SNS; RabbitMQ; Kafka; Azure Service Bus; Other | None | Optional |
| `B03` | Background work & integrations | External system integration | Sample HTTP client integration; Specific providers; None | Sample HTTP client integration | Required |
| `B04` | Background work & integrations | Caching | None; In-memory; Redis adapter; In-memory + Redis | None | Optional |
| `B05` | Background work & integrations | Object storage | None; S3-compatible adapter; Azure Blob; Google Cloud Storage | None | Optional |
| `B06` | Background work & integrations | Notifications | None; Email adapter; Email + SMS; Push; Other | None | Optional |
| `B07` | Background work & integrations | Real-time | None; SignalR / WebSocket; Server-Sent Events | None | Optional |
| `B08` | Background work & integrations | Cloud integrations | AWS-compatible behind interfaces; Azure behind interfaces; GCP behind interfaces; None | AWS-compatible behind interfaces | Required |
| `O01` | Observability | Logging provider (behind the framework logging interface) | Serilog; NLog; Framework built-in; Logback / Log4j2; Pino / Winston; structlog; zap / slog; Other | Serilog | Required |
| `O02` | Observability | Tracing & metrics | OpenTelemetry (OTLP); AWS CloudWatch; Prometheus + Grafana; Datadog; None for now | OpenTelemetry (OTLP) | Required |
| `O03` | Observability | Correlation ID header | X-Correlation-ID; X-Request-ID; W3C traceparent only | X-Correlation-ID | Required |
| `O04` | Observability | Health checks | Liveness + readiness; Single /health endpoint | Liveness + readiness | Required |
| `T01` | Testing & quality | Unit test framework | xUnit; NUnit; MSTest; JUnit 5; Jest / Vitest; pytest; Go testing; Other | xUnit | Required |
| `T02` | Testing & quality | Mocking library | NSubstitute; Moq; FakeItEasy; Mockito / MockK; Jest mocks; unittest.mock; gomock / testify; Other | NSubstitute | Required |
| `T03` | Testing & quality | Integration test dependencies | Testcontainers; In-memory fakes; Shared test environment | Testcontainers | Required |
| `T04` | Testing & quality | Test types to scaffold | Answer Yes / No for each option below | n/a (group, answer each sub-choice) | Required |
| `T04.UNIT` | Testing & quality | Unit tests | Yes; No | Yes | Required |
| `T04.INT` | Testing & quality | Integration tests | Yes; No | Yes | Required |
| `T04.ARCH` | Testing & quality | Architecture (dependency rule) tests | Yes; No | No | Required |
| `T04.E2E` | Testing & quality | End-to-end smoke tests | Yes; No | No | Required |
| `T05` | Testing & quality | Unit test coverage | Coverage report; Coverage report + minimum threshold; None | Coverage report | Required |
| `T06` | Testing & quality | Code formatter | dotnet format; Spotless / google-java-format; ktlint; Prettier; Ruff / Black; gofmt; Other | dotnet format | Required |
| `T07` | Testing & quality | Lint / static analysis | Roslyn analyzers; Checkstyle / SpotBugs; detekt; ESLint; Ruff / Pylint; golangci-lint; Other | Roslyn analyzers | Required |
| `DEV01` | Development & delivery | Local development environment | Docker Compose; .NET Aspire; Dev Containers; Local services (no containers) | Docker Compose | Required |
| `DEV02` | Development & delivery | Local secrets (outside source code) | User secrets + git-ignored .env; Git-ignored .env only; Local secret manager | User secrets + git-ignored .env | Required |
| `DEV03` | Development & delivery | Container image | Dockerfile (multi-stage); Buildpacks / Jib; None | Dockerfile (multi-stage) | Required |
| `SEC02` | Security | Data sensitivity | Public; Internal; Personal data; Financial / regulated; Need assessment | none (ask) | Required |
| `SEC03` | Security | Secret store when deployed | AWS Secrets Manager; Azure Key Vault; HashiCorp Vault; Platform environment variables; Not decided | AWS Secrets Manager | Required |
| `SEC04` | Security | Audit trail of user actions | Yes; No | No | Optional |
