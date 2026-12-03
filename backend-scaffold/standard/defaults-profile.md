# Defaults Profile

This file is the baseline answer for every choice that has a default. Use it when the user gives no answer for a choice. The choices are defined in `choices.md`.

## The one departure from the original default

`A01 = "Clean Architecture"`. The original default for A01 in `choices.md` is "Layered architecture". This profile uses Clean Architecture instead.

Why:

1. The architecture guide recommends Clean Architecture for the layers Domain, Application, Infrastructure and Api.
2. The dependency directions of Clean Architecture are the ones the checklist (CB-02) and the architecture tests (TST-05) verify.

Every other default below equals the Default column of `choices.md`.

## Choices that must be supplied

These choices have no default. Stop and ask the user before scaffolding.

| ID | Question to ask |
|---|---|
| `P01` | Describe the product, domain and main users. |
| `P02` | What is the solution / root package name (for example Acme.Orders, com.acme.orders)? |
| `P03` | What is the project stage: Prototype / proof of concept; MVP; Production launch; Mature production system; Migration / modernization? |
| `A02` | Which modules / main resources should be scaffolded (comma separated; the first gets the sample CRUD)? |
| `SEC02` | What is the data sensitivity: Public; Internal; Personal data; Financial / regulated; Need assessment? |

## Baseline answers

| ID | Baseline answer | Note |
|---|---|---|
| `P04` | Small / uncertain | |
| `L01` | C# / .NET | |
| `L02` | Current LTS | |
| `L03` | ASP.NET Core Web API | |
| `L04` | Strict (nullable / strict types + warnings as errors) | |
| `A01` | Clean Architecture | Departure from the `choices.md` default (Layered architecture). |
| `A03` | Source-generated mapper (Mapperly / MapStruct) | |
| `API01` | REST | |
| `API02` | URL path (/api/v1) | |
| `API09` | Code-first (OpenAPI generated from code) | |
| `API10` | kebab-case | |
| `API03` | Standard envelope (data + meta) | |
| `API04` | ProblemDetails (RFC 9457) | |
| `API05` | OpenAPI + Swagger UI | |
| `API06` | FluentValidation | |
| `API07.PAG` | Yes | |
| `API07.FLT` | Yes | |
| `API07.IDEM` | Yes | |
| `API07.RATE` | Yes | |
| `API07.CORS` | Yes | |
| `API08` | Offset (page / pageSize) | |
| `D01` | Provider-neutral (PostgreSQL by default) | |
| `D02` | ORM (EF Core / JPA / Prisma / SQLAlchemy) | |
| `D03` | ORM migrations | |
| `D04` | UUID v7 | |
| `D05` | Hard delete | |
| `D06` | CreatedAt/By + UpdatedAt/By | |
| `D07` | Optimistic (row version / ETag) | |
| `I01` | Pluggable JWT / OIDC (provider chosen per deployment) | |
| `I02` | Permission / policy-based | |
| `I03` | Not needed | |
| `I04` | No | |
| `B01` | In-process worker (hosted service) | |
| `B02` | None | |
| `B03` | Sample HTTP client integration | |
| `B04` | None | |
| `B05` | None | |
| `B06` | None | |
| `B07` | None | |
| `B08` | AWS-compatible behind interfaces | |
| `O01` | Serilog | |
| `O02` | OpenTelemetry (OTLP) | |
| `O03` | X-Correlation-ID | |
| `O04` | Liveness + readiness | |
| `T01` | xUnit | |
| `T02` | NSubstitute | |
| `T03` | Testcontainers | |
| `T04.UNIT` | Yes | |
| `T04.INT` | Yes | |
| `T04.ARCH` | No | |
| `T04.E2E` | No | |
| `T05` | Coverage report | |
| `T06` | dotnet format | |
| `T07` | Roslyn analyzers | |
| `DEV01` | Docker Compose | |
| `DEV02` | User secrets + git-ignored .env | |
| `DEV03` | Dockerfile (multi-stage) | |
| `SEC03` | AWS Secrets Manager | |
| `SEC04` | No | |

## Notes

- The group rows `API07` and `T04` have no answer of their own. Their sub-choices carry the answers.
- The baseline names C# / .NET. The .NET-specific libraries for each default live in `stack-dotnet/profile.md`.
- When the user changes L01 or L03, the stack folder for the baseline no longer applies. Ask the user for a matching stack folder or supply one.
