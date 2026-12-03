# ADR-005: ASP.NET Core OpenAPI generation with Swagger UI

## Context

API05 is OpenAPI + Swagger UI and API09 is code-first. The standard's stack notes show Swashbuckle `AddSwaggerGen` but list only the `Swashbuckle.AspNetCore.SwaggerUI` package.

## Decision

Generate one OpenAPI document per API version with `Microsoft.AspNetCore.OpenApi` (`AddOpenApi("v1")`, served at `/openapi/v1.json`) and serve Swagger UI from `Swashbuckle.AspNetCore.SwaggerUI` with one entry per version. A document transformer adds the bearer scheme and publishes concrete `/api/v1/...` paths. The page is on in Development and Staging, and off in Production unless `Documentation:Enabled` is true.

## Consequences

- The `Asp.Versioning.OpenApi` integration is not used, so its analyzer hints AV0027, AV0029 and AV0030 are suppressed.
- A new API version needs one more `AddOpenApi("v2")` call.

## Alternatives rejected

- Swashbuckle `AddSwaggerGen`: needs the full Swashbuckle package, which the package list does not name.
