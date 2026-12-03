# Area 2: API

This file holds checklist items API-01 to API-16. Some items always apply and some depend on choices. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `API-01` Has a sample CRUD API endpoint

- Level: MUST
- Trigger: Always
- Requirement: One complete resource (the first module in A02) with Create, Get by ID, List, Update and Delete. Each operation goes through every layer and has tests. This resource is the reference pattern for all future features.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  POST   /api/v1/products
  GET    /api/v1/products/{id}
  GET    /api/v1/products?page=1&pageSize=20
  PUT    /api/v1/products/{id}
  DELETE /api/v1/products/{id}
  ```

- How to verify: All five operations pass integration tests.

### `API-02` Has API versioning configured

- Level: MUST
- Trigger: Always
- Requirement: Versioning follows API02. Responses report the API version. When a version is marked deprecated, its responses carry Deprecation and Sunset headers. When no version is deprecated, there is nothing to build or check for them.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddApiVersioning(o => {
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.ReportApiVersions = true;
  }).AddApiExplorer(o => o.GroupNameFormat = "'v'V");
  // Route: /api/v{version:apiVersion}/products
  ```

- How to verify: A request to the version 1 path works and the response carries a header that lists the supported versions.

### `API-03` Has an API documentation page with versioning

- Level: MUST
- Trigger: `API01 = "REST"` or `API01 = "REST + gRPC"`
- Requirement: One OpenAPI document per API version (API05). Each document describes the security scheme and the error responses. The documentation page has a version selector. The page is disabled in Production unless approved.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  /swagger -> dropdown 'v1', 'v2'
  /openapi/v1.json, /openapi/v2.json
  Bearer security scheme + ProblemDetails responses documented
  ```

- How to verify: The documentation page lists every endpoint of each version.

### `API-04` Has validation on requests

- Level: MUST
- Trigger: Always
- Requirement: Every request object is validated (API06) before it reaches business logic. A failure returns 400 in the standard error format with field errors. Business rules are also enforced in the domain.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  public class CreateProductValidator : AbstractValidator<CreateProductRequest> {
    public CreateProductValidator() {
      RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
      RuleFor(x => x.Price).GreaterThan(0);
    }
  }
  ```

- How to verify: An invalid request returns 400 with an error entry for the invalid field (for example `errors.name`).

### `API-05` Has the same response format for ALL successful requests

- Level: MUST
- Trigger: Always
- Requirement: Every successful response that has a JSON body uses the API03 format. A shared helper or filter produces it, not hand-built code per endpoint. A 201 Created response uses the format and adds a Location header. These responses carry no envelope: 204 No Content, 304 Not Modified, HEAD, redirects (302 / 307), file and stream downloads, and health endpoints.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  200 / 201 ->
  {
    "data": { "id": "0190...", "name": "Coffee" },
    "meta": { "page": 1, "pageSize": 20, "total": 135 }
  }
  DELETE /api/v1/products/{id} -> 204, no body
  GET /api/v1/files/{id}/download -> 302 Location: <pre-signed URL>
  ```

- How to verify: A contract test checks that every JSON success response has the same shape. 204 responses have no body.

### `API-06` Has the same error response format for ALL scenarios

- Level: MUST
- Trigger: Always
- Requirement: These cases all return the API04 format with a trace ID and a correlation ID: validation (400), 401, 403, 404 (including unknown routes), 405, 409, 412, 415, 429 and 500. This includes errors raised by middleware (authentication, routing, rate limiter).
- Example (C# / ASP.NET Core, illustrative):

  ```text
  {
    "type": "https://errors.example.com/validation",
    "title": "Validation failed",
    "status": 400,
    "traceId": "00-4bf9...",
    "correlationId": "c-7f3a...",
    "errors": { "name": ["Name is required"] }
  }
  services.AddProblemDetails(); app.UseStatusCodePages();
  JwtBearer OnChallenge / OnForbidden write ProblemDetails
  ```

- How to verify: Tests hit each status code and assert the same JSON shape.

### `API-07` Has a centralized error handler for all exceptions

- Level: MUST
- Trigger: Always
- Requirement: One global handler maps exception types to status codes. It logs once with the correlation ID. Outside Development it hides stack traces, SQL and internal messages.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  class GlobalExceptionHandler : IExceptionHandler
    NotFoundException   -> 404
    ConflictException   -> 409
    ValidationException -> 400
    anything else       -> 500 "An unexpected error occurred"
  app.UseExceptionHandler();
  ```

- How to verify: A thrown test exception returns a 500 with a safe body and writes one error log entry.

### `API-08` Has mapping objects between layers

- Level: MUST
- Trigger: Always
- Requirement: Data moves request object -> command -> entity -> response object, using A03. The API never returns entities.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  [Mapper]
  public partial class ProductMapper {
    public partial ProductResponse ToResponse(Product product);
    public partial Product ToEntity(CreateProductRequest request);
  }
  ```

- How to verify: No domain entity type appears in the API description schemas.

### `API-09` Has pagination, filtering and sorting

- Level: MUST
- Trigger: `API07.PAG = "Yes"` or `API07.FLT = "Yes"`
- Requirement: Collection endpoints use API08 paging. The default page size is 20 and the maximum is 100. The order is stable, with ties broken on ID. Filter and sort fields are allow-listed. An unknown field returns 400. The `sort` query parameter holds one field name. A leading minus sign (`-field`) means descending order, no sign means ascending.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  GET /api/v1/products?page=2&pageSize=20&sort=-createdAt&status=active
  pageSize=500 -> 400 (max 100)
  sort=password -> 400
  ```

- How to verify: Tests cover the maximum page size and an unknown sort field.

### `API-10` Has idempotency for high-impact operations

- Level: MUST
- Trigger: `API07.IDEM = "Yes"`
- Requirement: Endpoints with high impact, such as payment or booking creation, accept an Idempotency-Key header. The key, a hash of the request and the response are stored (24 hours by default). A replay returns the stored response. The same key with a different body returns 422. A concurrent duplicate returns 409.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  POST /api/v1/bookings
  Idempotency-Key: 7f3c2a9e-...
  -> a second identical call returns the same 201 body without creating a new booking
  ```

- How to verify: Tests cover a replay, a mismatched body and a concurrent duplicate.

### `API-11` Has rate limiting

- Level: MUST
- Trigger: `API07.RATE = "Yes"`
- Requirement: Limits apply per user or client (per IP address for anonymous callers) and come from configuration. An exceeded limit returns 429 with a Retry-After header in the standard error format.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddRateLimiter(o => o.AddFixedWindowLimiter("default", l => {
    l.PermitLimit = 100; l.Window = TimeSpan.FromMinutes(1);
  }));
  ```

- How to verify: A test exceeds the limit and receives 429.

### `API-12` Has CORS configured

- Level: MUST
- Trigger: `API07.CORS = "Yes"`
- Requirement: Allowed origins are explicit and come from configuration. Never allow any origin together with credentials.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  "Cors": { "AllowedOrigins": ["https://app.example.com"] }
  policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
  ```

- How to verify: A request from an unlisted origin gets no CORS headers.

### `API-13` Has HTTPS, security headers and request limits

- Level: MUST
- Trigger: Always
- Requirement: Outside Development, requests redirect to HTTPS and the HSTS header is sent. Responses carry X-Content-Type-Options: nosniff. Authenticated responses carry Cache-Control: no-store. A maximum request body size and a request timeout are configured.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  app.UseHsts(); app.UseHttpsRedirection();
  Kestrel Limits.MaxRequestBodySize = 1_048_576 (1 MB)
  services.AddRequestTimeouts(o => o.DefaultPolicy = new() { Timeout = TimeSpan.FromSeconds(30) });
  ```

- How to verify: An oversized body returns 413. An integration test finds the headers.

### `API-14` Has RESTful resource design

- Level: MUST
- Trigger: `API01 = "REST"` or `API01 = "REST + gRPC"`
- Requirement: Resources are plural nouns in the API10 naming style. Nest resources only for real ownership, at most 2 levels. Paths contain no verbs, except explicit actions that are not CRUD. IDs go in the path and filters go in the query string.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Good:
    GET  /api/v1/products
    GET  /api/v1/orders/{orderId}/items
    POST /api/v1/orders/{orderId}/cancel   (action)
    GET  /api/v1/product-categories?parentId=12
  Bad:
    GET  /api/v1/getProducts
    POST /api/v1/product/delete?id=5
    GET  /api/v1/ProductCategories
  ```

- How to verify: A route review of the API description finds no verbs, only plural nouns and one naming style.

### `API-15` Has correct HTTP methods and status codes

- Level: MUST
- Trigger: `API01 = "REST"` or `API01 = "REST + gRPC"`
- Requirement: GET and HEAD are safe. PUT and DELETE are idempotent. PATCH updates part of a resource. Success codes follow the table in the example. Errors use the `API-06` format. Never return 200 with an error in the body. A 405 response includes an Allow header.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  GET    /products        -> 200 (list)
  GET    /products/{id}   -> 200 | 404
  POST   /products        -> 201 + Location: /api/v1/products/{id} | 400 | 409
  PUT    /products/{id}   -> 200 | 204 | 404 | 409 | 412
  PATCH  /products/{id}   -> 200 | 204 | 404 | 409
  DELETE /products/{id}   -> 204 | 404
  Async job accepted      -> 202 + Location: /api/v1/jobs/{jobId}
  ```

- How to verify: Integration tests assert the status code and the Location header for every sample CRUD operation.

### `API-16` Has the OpenAPI contract as the source of truth

- Level: MUST
- Trigger: (`API01 = "REST"` or `API01 = "REST + gRPC"`) and `API09 = "Contract-first (OpenAPI spec written first)"`
- Requirement: The specification is written first in `api/openapi.yaml` and reviewed like code. Server interfaces and request / response objects are generated from it. The envelope (`API-05`) and the error format (`API-06`) are shared schemas that every operation reuses. CI fails when the implemented API and the specification differ.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  api/openapi.yaml
    components/schemas: ProductResponse, Envelope, ProblemDetails
    every operation: 4XX/5XX -> $ref '#/components/responses/Problem'
  NSwag / openapi-generator generates DTOs at build time
  CI: oasdiff breaking api/openapi.yaml <generated spec> -> fail on difference
  ```

- How to verify: Changing an endpoint without updating the specification fails CI.
