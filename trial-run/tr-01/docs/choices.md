# Effective Choices

Answers recorded before scaffolding. "User" means the user supplied the answer. "Default" means the answer comes from the defaults profile of the standard.

| ID | Effective answer | Source |
|---|---|---|
| `P01` | Order management API for small retail shops, used by shop staff | User |
| `P02` | Acme.Orders | User |
| `P03` | Prototype / proof of concept | User |
| `P04` | Small / uncertain | Default |
| `L01` | C# / .NET | Default |
| `L02` | Current LTS | Default |
| `L03` | ASP.NET Core Web API | Default |
| `L04` | Strict (nullable / strict types + warnings as errors) | Default |
| `A01` | Clean Architecture | Default |
| `A02` | products | User |
| `A03` | Source-generated mapper (Mapperly / MapStruct) | Default |
| `API01` | REST | Default |
| `API02` | URL path (/api/v1) | Default |
| `API09` | Code-first (OpenAPI generated from code) | Default |
| `API10` | kebab-case | Default |
| `API03` | Standard envelope (data + meta) | Default |
| `API04` | ProblemDetails (RFC 9457) | Default |
| `API05` | OpenAPI + Swagger UI | Default |
| `API06` | FluentValidation | Default |
| `API07.PAG` | Yes | Default |
| `API07.FLT` | Yes | Default |
| `API07.IDEM` | Yes | Default |
| `API07.RATE` | Yes | Default |
| `API07.CORS` | Yes | Default |
| `API08` | Offset (page / pageSize) | Default |
| `D01` | Provider-neutral (PostgreSQL by default) | Default |
| `D02` | ORM (EF Core / JPA / Prisma / SQLAlchemy) | Default |
| `D03` | ORM migrations | Default |
| `D04` | UUID v7 | Default |
| `D05` | Hard delete | Default |
| `D06` | CreatedAt/By + UpdatedAt/By | Default |
| `D07` | Optimistic (row version / ETag) | Default |
| `I01` | Pluggable JWT / OIDC (provider chosen per deployment) | Default |
| `I02` | Permission / policy-based | Default |
| `I03` | Not needed | Default |
| `I04` | No | Default |
| `B01` | In-process worker (hosted service) | Default |
| `B02` | None | Default |
| `B03` | Sample HTTP client integration | Default |
| `B04` | None | Default |
| `B05` | None | Default |
| `B06` | None | Default |
| `B07` | None | Default |
| `B08` | AWS-compatible behind interfaces | Default |
| `O01` | Serilog | Default |
| `O02` | OpenTelemetry (OTLP) | Default |
| `O03` | X-Correlation-ID | Default |
| `O04` | Liveness + readiness | Default |
| `T01` | xUnit | Default |
| `T02` | NSubstitute | Default |
| `T03` | Testcontainers | Default |
| `T04.UNIT` | Yes | Default |
| `T04.INT` | Yes | Default |
| `T04.ARCH` | No | Default |
| `T04.E2E` | No | Default |
| `T05` | Coverage report | Default |
| `T06` | dotnet format | Default |
| `T07` | Roslyn analyzers | Default |
| `DEV01` | Docker Compose | Default |
| `DEV02` | User secrets + git-ignored .env | Default |
| `DEV03` | Dockerfile (multi-stage) | Default |
| `SEC02` | Internal | User |
| `SEC03` | AWS Secrets Manager | Default |
| `SEC04` | No | Default |

Group rows `API07` and `T04` have no answer of their own.
