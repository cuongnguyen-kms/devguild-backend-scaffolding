# SPEC-003 (C# / ASP.NET Core): Cross-Cutting Concerns

ID: SPEC-003
Implements: `../specs/spec-003-cross-cutting-concerns.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET packages, code and commands for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass or choice.

## Files created

The files of this pass are the rows of `file-map.md` with the pass SPEC-003: `ApiPipeline.cs`, the `Settings/` classes for authentication, limits, rate limit, CORS and documentation, the files in `Http/`, `Auth/`, `Logging/` and `Health/` of the Api project, the files of `Common/` in Application and `DomainException.cs` in Domain. Each type has its own file, except the files that `file-map.md` lists under "Files that group types".

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Correlation-Header>` | `O03` | `X-Correlation-ID` |

## Packages

Add each package with `dotnet add <project> package <name>` and move the version to `Directory.Packages.props` (CB-08). Add a package only when its row applies.

| Project | Package | Item | Applies when |
|---|---|---|---|
| Api | `FluentValidation.DependencyInjectionExtensions` | 6 | `API06 = "FluentValidation"` |
| Application | `Riok.Mapperly` | 7 | `A03` is the source-generated mapper |
| Api | `Asp.Versioning.Mvc.ApiExplorer` (it brings `Asp.Versioning.Http`) | 9, 10 | `API02 = "URL path (/api/v1)"` |
| Api | `Microsoft.AspNetCore.OpenApi`, `Swashbuckle.AspNetCore.SwaggerUI` | 10 | `API05 = "OpenAPI + Swagger UI"` |
| Api | `Microsoft.AspNetCore.Authentication.JwtBearer` | 12 | `I01` is a JWT or OIDC option |
| Api | `Serilog.AspNetCore` | 16, 17 | `O01 = "Serilog"` |
| Api | `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 20 | `O02` is not "None for now" |
| Infrastructure | `OpenTelemetry.Instrumentation.EntityFrameworkCore`, `AspNetCore.HealthChecks.NpgSql` | 19, 20 | Added in SPEC-004 with the database, not in this pass |
| Infrastructure | `Microsoft.Extensions.Http.Resilience` (the typed `HttpClient` and its resilience handler live in this project, as in `checklist/05-background-work-and-integrations.md`) | 23 and the sample client of `B03` | `I03` is not "Not needed", or `B03` is a sample HTTP client integration |

Pin these versions, which the trial run proved with `net10.0` (use a newer patch version when one exists, and keep the same major version):

| Package | Version |
|---|---|
| `Asp.Versioning.Mvc.ApiExplorer` | `10.2.1` |
| `Microsoft.AspNetCore.OpenApi`, `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.x` (same as the SDK) |
| `Swashbuckle.AspNetCore.SwaggerUI` | `10.3.1` |
| `Serilog.AspNetCore` | `10.0.0` |
| `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Exporter.OpenTelemetryProtocol` | `1.21.0` |
| `OpenTelemetry.Instrumentation.EntityFrameworkCore` | `1.21.0-beta.2` (only a beta exists, so allow this one pre-release package) |
| `AspNetCore.HealthChecks.NpgSql` | `9.0.0` |
| `Microsoft.Extensions.Http.Resilience` | `10.11.1` |

The code in this file uses no other package. `Serilog.Formatting.Compact`, `Serilog.Enrichers.Sensitive`, `Asp.Versioning.OpenApi` and Swashbuckle's `AddSwaggerGen` are not used.

```bash
dotnet add src/<Root>.Api package FluentValidation.DependencyInjectionExtensions
dotnet add src/<Root>.Application package Riok.Mapperly
```

## Steps

### Request pipeline

1. Build the pipeline in `UseApi` (`src/<Root>.Api/ApiPipeline.cs`) in this order. Do not reorder. (Item 1)

   ```csharp
   public static WebApplication UseApi(this WebApplication app)
   {
       app.UseMiddleware<CorrelationMiddleware>();
       app.UseExceptionHandler();
       app.UseStatusCodePages();
       app.UseRequestTimeouts();
       if (!app.Environment.IsDevelopment())
       {
           app.UseHsts();
           app.UseHttpsRedirection();
       }
       app.UseMiddleware<SecurityHeadersMiddleware>();
       app.UseCors("Default");
       app.UseSwaggerUI(/* step 10 */);   // only when documentation is enabled
       app.UseAuthentication();
       app.UseRateLimiter();
       app.UseAuthorization();
       app.UseMiddleware<RequestBufferingMiddleware>();   // only when API07.IDEM = "Yes" (step 22)
       app.MapApi();
       return app;
   }
   ```

   Put the pipeline and `MapApi` in `src/<Root>.Api/ApiPipeline.cs`, in one static class `ApiPipeline` (`file-map.md`). Place `UseRateLimiter` after `UseAuthentication`, so that the limiter sees the user and can partition by the `sub` claim (step 14). A limiter placed before authentication never sees a user and always partitions by address. Place `UseSwaggerUI` before `UseAuthentication`. The fallback policy of step 12 applies to every request that reaches authorization, so Swagger UI placed after it returns 401. The OpenAPI document endpoint is a mapped endpoint and uses `AllowAnonymous()` instead. `MapApi` maps the health, development token, OpenAPI document and versioned endpoints. Its signature is `public static WebApplication MapApi(this WebApplication app)`: it takes no other parameter. It reads `IOptions<DocumentationSettings>` from `app.Services` to decide whether to map the OpenAPI document endpoint, and `UseApi` reads the same option for `UseSwaggerUI`.

2. Write `CorrelationMiddleware` in `src/<Root>.Api/Http/CorrelationMiddleware.cs`. It reads the header from `O03`, or generates a GUID. It stores the value in `HttpContext.Items`, opens a log scope, writes the response header before the response starts, and exposes the value to outbound calls. (Item 2)

   ```csharp
   public sealed class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
   {
       public const string Header = "X-Correlation-ID";

       public async Task InvokeAsync(HttpContext context)
       {
           var id = context.Request.Headers[Header].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
           context.Items[Header] = id;
           context.Response.OnStarting(() =>
           {
               context.Response.Headers[Header] = id;
               return Task.CompletedTask;
           });
           using (logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = id }))
           {
               await next(context);
           }
       }
   }
   ```

   Forward the value on outbound calls with a `DelegatingHandler`, `CorrelationForwardingHandler` (`src/<Root>.Infrastructure/ExternalReference/CorrelationForwardingHandler.cs`), registered on every typed `HttpClient`. It reads the id through `ICorrelationContext` (Application, `Common/Abstractions.cs`), which `HttpCorrelationContext` (`src/<Root>.Api/Http/HttpCorrelationContext.cs`) implements from `HttpContext.Items`. Register `HttpCorrelationContext` as a singleton in `AddApi`; it reads the current request through `IHttpContextAccessor`, and its `Id` property is `string?` (null outside a request). The scope above is not enough for the log output: step 17 copies `correlationId`, `traceId` and `userId` into every log event.

3. Write the global error handler as an `IExceptionHandler` and register it with `AddExceptionHandler<GlobalExceptionHandler>()` and `AddProblemDetails()`. (Item 3)

   Define the application exceptions in `src/<Root>.Application/Common/Exceptions.cs` (the four classes in one file, as `file-map.md` states) and `DomainException` in `src/<Root>.Domain/Common/DomainException.cs`. Each is a `sealed class` that derives from `Exception` and has the three standard constructors (none, message, message and inner exception). No other layer defines an exception for these statuses.

   | Exception | Raised when | Status | Title |
   |---|---|---|---|
   | `NotFoundException` | An entity does not exist, or is not visible to the caller | 404 | Not found |
   | `ConflictException` | A change conflicts with the current state (stale update, duplicate value) | 409 | Conflict |
   | `PreconditionFailedException` | The `If-Match` value does not match the current row version | 412 | Precondition failed |
   | `ExternalServiceException` | An external system failed (map provider errors to it) | 502, generic message | Bad gateway |
   | `DomainException` (Domain layer) | A business rule is broken | 400 | Business rule violated |
   | `ValidationException` (FluentValidation) | Validation failed | 400 with `errors` | Validation failed |
   | `BadHttpRequestException` | The server rejected the request (for example an oversized body) | the status of the exception (413, 415 or 400) | by status |
   | `OperationCanceledException` when the request was aborted | The client disconnected | no body, log at Debug | none |
   | any other exception | Unexpected | 500, generic message | Server error |

   There is no exception type for 422. The idempotency filter (step 22) returns the 422 `ProblemDetails` directly with `Results.Problem(statusCode: 422, ...)`, and returns the 409 for a request in progress the same way. Do not add an exception for them.

   Write each body through `IProblemDetailsService.TryWriteAsync` so that step 5 adds `traceId` and `correlationId`. Log each exception once: `logger.LogError(exception, ...)` for status 500 and above, and a Warning with the status and the exception type name for the others. In every environment, including Development, write a generic `detail` for a 500 (`An unexpected error occurred.`) and no stack trace, SQL or inner message in the body. The log entry holds the exception. Put the handler in `src/<Root>.Api/Http/GlobalExceptionHandler.cs`.

### Response and error format

4. Wrap every JSON success body in the format of `API03` through one result filter, `SuccessEnvelopeFilter`, applied to every endpoint group. (Item 4)

   ```json
   { "data": { }, "meta": { "apiVersion": "1" } }
   ```

   The version prints as `1`, not `1.0`: `RequestedApiVersion.ToString()` drops a zero minor part. The README and every test use this text. The OpenAPI document (step 10) shows the unwrapped body of each operation, not the envelope. This is accepted: the document describes the payload type, and the envelope is the same for every operation. State it in the README section "Reference pattern".

   Write `SuccessEnvelopeFilter` in `src/<Root>.Api/Http/SuccessEnvelopeFilter.cs` and `EnvelopeResult` in `src/<Root>.Api/Http/EnvelopeResult.cs`.

   Return 201 through `Results.Created(location, value)`. The filter keeps the status code and the headers of the inner result (for example `Location`) in this way: it runs the inner result against `Stream.Null`, so the status and headers are set and no body is written, and then writes the enveloped body with `WriteAsJsonAsync`. Wrap the result in a small `IResult` class, `EnvelopeResult(inner, data)`:

   ```csharp
   internal sealed class EnvelopeResult(IResult inner, object data) : IResult
   {
       public async Task ExecuteAsync(HttpContext httpContext)
       {
           var original = httpContext.Response.Body;
           httpContext.Response.Body = Stream.Null;
           try { await inner.ExecuteAsync(httpContext); }
           finally { httpContext.Response.Body = original; }

           var apiVersion = httpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.ToString();
           await httpContext.Response.WriteAsJsonAsync(new { data, meta = new { apiVersion } }, httpContext.RequestAborted);
       }
   }
   ```

   `SuccessEnvelopeFilter` returns `new EnvelopeResult(inner, value)` when the result is an `IStatusCodeHttpResult` with a status from 200 to 299 except 204, and an `IValueHttpResult` with a value. For a paged result (a value that implements `IPagedResult`, step 11) it adds `page`, `pageSize` and `totalCount` to `meta`. The filter skips 204, 304, HEAD, redirects, file results and the health endpoints.

   Filter order on a group: add the idempotency filter first and the envelope filter second (`AddEndpointFilter<IdempotencyFilter>()`, then `AddEndpointFilter<SuccessEnvelopeFilter>()`). The first filter added is the outer one. So the idempotency filter sees the final, enveloped response, stores it, and replays it unchanged. The create endpoint carries `.WithMetadata(new IdempotentMetadata())`, which switches the idempotency filter on for that endpoint only.

5. Write every error as `ProblemDetails` (RFC 9457) for `API04 = "ProblemDetails (RFC 9457)"`. Use `AddProblemDetails` with `CustomizeProblemDetails` to add `traceId` and `correlationId` to each body. (Item 5)

   ```csharp
   services.AddProblemDetails(options =>
       options.CustomizeProblemDetails = ctx =>
       {
           ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? ctx.HttpContext.TraceIdentifier;
           ctx.ProblemDetails.Extensions["correlationId"] = ctx.HttpContext.Items[CorrelationMiddleware.Header];
       });
   ```

   Call `app.UseStatusCodePages()` with no arguments (step 1). Because `AddProblemDetails()` is registered, it writes a `ProblemDetails` body for every empty 4xx or 5xx response, which covers 401, 403, 404 (unknown routes), 405, 412, 415 and 429, and the customization above adds `traceId` and `correlationId`. Write no custom status page. The 405 response keeps the `Allow` header that routing sets, because the status page only writes the body. A 400 from validation adds an `errors` object that maps each field name to its messages.

### Request handling

6. Register validators from the Application assembly and run them in an endpoint filter, `ValidationFilter<T>` (`src/<Root>.Api/Http/ValidationFilter.cs`). A failure returns 400 in the error format with errors per field. (Item 6)

   ```csharp
   services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();
   ```

7. Write one mapper class per aggregate with `[Mapper]`. Map request to command, command to entity, entity to response. No entity type appears in a public signature of the Api project. (Item 7)

   ```csharp
   [Mapper]
   public static partial class ProductMapper
   {
       public static partial ProductResponse ToResponse(Product entity);
   }
   ```

8. Write `SecurityHeadersMiddleware` in `src/<Root>.Api/Http/SecurityHeadersMiddleware.cs`. It adds `X-Content-Type-Options: nosniff`, and `Cache-Control: no-store` on authenticated responses. Set the body size limit and request timeout from settings. (Item 8)

   Configure the limits through the options pattern, because the settings are not available before the host is built. Do not call `ConfigureKestrel` with a settings value.

   ```csharp
   services.AddOptions<KestrelServerOptions>()
       .Configure<IOptions<LimitsSettings>>((o, limits) => o.Limits.MaxRequestBodySize = limits.Value.MaxBodyBytes);
   services.AddRequestTimeouts();
   services.AddOptions<RequestTimeoutOptions>()
       .Configure<IOptions<LimitsSettings>>((o, limits) =>
           o.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(limits.Value.TimeoutSeconds) });
   ```

   Kestrel enforces the limit only on a real server. The test server ignores it. So `SecurityHeadersMiddleware` also compares `context.Request.ContentLength` with `MaxBodyBytes` and throws `BadHttpRequestException("The request body is too large.", StatusCodes.Status413PayloadTooLarge)`. The error handler of step 3 maps it to 413. In the same middleware, set `IHttpMaxRequestBodySizeFeature.MaxRequestBodySize` when the feature is not read-only, so that a body without a `Content-Length` header is also limited. A test that checks 413 sends a `Content-Length` header larger than the limit. Add `app.UseRequestTimeouts()` after the status code pages (step 1).

### API versioning and documentation

9. Add URL-path versioning (`API02`), with `v1` first. Report the version on every response. (Item 9)

   ```csharp
   services.AddApiVersioning(o =>
   {
       o.DefaultApiVersion = new ApiVersion(1, 0);
       o.AssumeDefaultVersionWhenUnspecified = false;
       o.ReportApiVersions = true;
       o.ApiVersionReader = new UrlSegmentApiVersionReader();
   }).AddApiExplorer(o => o.GroupNameFormat = "'v'V");
   ```

   Group endpoints with `app.NewVersionedApi("<Module>").MapGroup("/api/v{version:apiVersion}/<resource>").HasApiVersion(1.0)`. Read the requested version in a filter or handler from `HttpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion` (namespace `Asp.Versioning`). `GetRequestedApiVersion()` is not available in minimal APIs.

   The versioning packages raise analyzer errors AV0027, AV0029 and AV0030, which fail the build under warnings as errors. Suppress exactly these three in `Directory.Build.props`:

   ```xml
   <NoWarn>$(NoWarn);AV0027;AV0029;AV0030</NoWarn>
   ```

   Deprecation headers apply only when a version is marked deprecated. The baseline has one version and none is deprecated, so build nothing for the headers and do not check them: there is nothing to build until a version is deprecated. When a later version replaces `v1`, mark `v1` with `HasDeprecatedApiVersion(1.0)` and add this filter to the group. It writes the headers only for a deprecated version:

   ```csharp
   public sealed class DeprecationHeadersFilter(IApiVersionDescriptionProvider provider) : IEndpointFilter
   {
       public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
       {
           var http = context.HttpContext;
           var requested = http.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion;
           var description = provider.ApiVersionDescriptions.FirstOrDefault(d => d.ApiVersion == requested);
           if (description is { IsDeprecated: true })
           {
               http.Response.Headers["Deprecation"] = "true";
               if (description.SunsetPolicy?.Date is { } sunset)
               {
                   http.Response.Headers["Sunset"] = sunset.ToString("R", CultureInfo.InvariantCulture);
               }
           }
           return await next(context);
       }
   }
   ```

10. Generate one OpenAPI document per version with the built-in ASP.NET Core OpenAPI (`AddOpenApi("v1", ...)`). Use no Swashbuckle generator (`AddSwaggerGen`). Declare the bearer security scheme in a document transformer. Error responses are declared on the endpoints with `ProblemDetails`. Serve Swagger UI from `Swashbuckle.AspNetCore.SwaggerUI` with one endpoint per version. Disable the UI and the document in Production unless the `Documentation:Enabled` setting is true. (Item 10)

    ```csharp
    services.AddOpenApi("v1", o => o.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" },
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

        // The URL segment holds the version. Publish /api/v1/... and drop the version parameter.
        var paths = new OpenApiPaths();
        foreach (var (path, item) in document.Paths)
        {
            foreach (var operation in item.Operations?.Values.ToList() ?? [])
            {
                var version = operation.Parameters?.FirstOrDefault(p => p.Name == "version");
                if (version is not null) operation.Parameters!.Remove(version);
            }
            paths[path.Replace("v{version}", "v1", StringComparison.Ordinal)] = item;
        }
        document.Paths = paths;
        return Task.CompletedTask;
    }));

    // in MapApi: serves /openapi/v1.json
    app.MapOpenApi().AllowAnonymous();

    // in UseApi, before authentication
    app.UseSwaggerUI(o =>
    {
        var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
        foreach (var d in provider.ApiVersionDescriptions)
            o.SwaggerEndpoint($"/openapi/{d.GroupName}.json", d.GroupName);
    });
    ```

    Add one `AddOpenApi("v2", ...)` call with the same transformer (and `"v2"` in the path replacement) for each new version. The document name equals the API explorer group name (`v1`).

    Check the Swagger UI by reading `/swagger/index.js`, not `swagger-config.json`. The UI no longer serves `swagger-config.json`. The document endpoint list is in `index.js`. A request to `/swagger/index.html` returns 200, and `/swagger/index.js` returns 200 and contains `/openapi/v1.json`.

11. Add paging, filtering and sorting support (item 11). Create `PagedQuery`, `IPagedResult` and `PagedResult<T>` in the Application layer (`Common/Paging.cs`). `IPagedResult` is a small interface with the properties `Page`, `PageSize` and `TotalCount`. `PagedResult<T>` is a record that has the `Items` list and implements `IPagedResult`. The envelope filter (step 4) reads `meta` from `IPagedResult`, so it needs no reflection. Offset style for `API08`.

    ```csharp
    public sealed record PagedQuery(
        [property: Range(1, int.MaxValue)] int Page = 1,
        [property: Range(1, 100)] int PageSize = 20,
        string? Sort = null);
    ```

    Allow-list filter and sort fields per resource. Order by the requested field, then by ID. An unknown field or a page size above 100 returns 400.

### Security

12. Add JWT bearer authentication (`I01`). Read `Authority` and `Audience` from a validated `AuthenticationSettings` section. Set a fallback policy that requires an authenticated user. Outside Development the token is validated against the authority. In Development no network call is made: the token is validated against a local signing key, with the authority used as the expected issuer. (Item 12)

    ```csharp
    services.AddSingleton<DevTokenService>();
    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<AuthenticationSettings>, IHostEnvironment, DevTokenService>((o, auth, env, dev) =>
        {
            o.MapInboundClaims = false;          // keep "sub" and "permission" as written in the token
            o.Audience = auth.Value.Audience;
            o.TokenValidationParameters.ValidateAudience = true;
            o.TokenValidationParameters.ValidateLifetime = true;
            if (env.IsDevelopment())
            {
                o.TokenValidationParameters.ValidateIssuer = true;
                o.TokenValidationParameters.ValidIssuer = auth.Value.Authority;
                o.TokenValidationParameters.IssuerSigningKey = dev.Key;
            }
            else
            {
                o.Authority = auth.Value.Authority;
            }
        });
    services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    ```

    Health, OpenAPI document and development token endpoints use `AllowAnonymous()`.

    Write the development token service and map its endpoint only when `IsDevelopment()` is true. The service is `src/<Root>.Api/Auth/DevTokenService.cs`, the request type is `src/<Root>.Api/Auth/DevTokenRequest.cs`, and the endpoint is mapped by `MapDevToken` in `src/<Root>.Api/Auth/DevTokenEndpoints.cs`, which `MapApi` calls. The signing key is created once per process run, so a token from an earlier run is invalid. Never read the key from a file or from configuration.

    ```csharp
    internal sealed class DevTokenService
    {
        private readonly SymmetricSecurityKey _key = new(RandomNumberGenerator.GetBytes(32));
        public SecurityKey Key => _key;

        public string Issue(string issuer, string audience, string subject, IEnumerable<string> permissions, TimeSpan lifetime)
        {
            var now = DateTime.UtcNow;
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = audience,
                Claims = new Dictionary<string, object>
                {
                    [JwtRegisteredClaimNames.Sub] = subject,
                    ["permission"] = permissions.ToArray(),
                },
                NotBefore = lifetime < TimeSpan.Zero ? now.Add(lifetime).AddMinutes(-10) : now,
                Expires = now.Add(lifetime),
                SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
            };
            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }

    internal sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);

    app.MapPost("/dev/token", (DevTokenRequest r, DevTokenService tokens, IOptions<AuthenticationSettings> auth) =>
            Results.Ok(new
            {
                accessToken = tokens.Issue(auth.Value.Authority, r.Audience ?? auth.Value.Audience, r.Subject,
                    r.Permissions ?? Permissions.All, TimeSpan.FromSeconds(r.ExpiresInSeconds ?? 3600)),
            }))
        .AllowAnonymous()
        .ExcludeFromDescription();
    ```

    The request body sets the test cases: a negative `ExpiresInSeconds` gives an expired token, and an `Audience` that differs from the configured one gives a wrong-audience token. The token validation allows a clock skew of 5 minutes (the default of `TokenValidationParameters.ClockSkew`), so a token that expired 60 seconds ago is still accepted. The expired-token test uses `ExpiresInSeconds = -3600`, which is outside the skew. Do not change the skew. `JsonWebTokenHandler` comes from `Microsoft.IdentityModel.JsonWebTokens`, which the JWT bearer package brings. Check 5 below uses tokens from this endpoint, and checks 3 and 6 use a valid one.

13. Add policy-based authorization (`I02`). Put permission names in one static class. Register one policy per permission. (Item 13)

    ```csharp
    public static class Permissions
    {
        public const string ProductsRead = "products:read";
        public const string ProductsWrite = "products:write";
        public const string ProductsDelete = "products:delete";

        public static readonly string[] All = [ProductsRead, ProductsWrite, ProductsDelete];
    }

    services.AddAuthorizationBuilder()
        .AddPolicy(Permissions.ProductsRead, p => p.RequireClaim("permission", Permissions.ProductsRead))
        .AddPolicy(Permissions.ProductsWrite, p => p.RequireClaim("permission", Permissions.ProductsWrite))
        .AddPolicy(Permissions.ProductsDelete, p => p.RequireClaim("permission", Permissions.ProductsDelete));
    ```

    The class names the permissions of the sample resource (`A02`), because the permission names are known from the module name: `<module>:read`, `<module>:write` and `<module>:delete`. This pass writes the constants, the `All` list and the three policies, so the pass needs nothing from SPEC-005. `All` lists every permission and is used by the development token endpoint when a request names none (step 12). SPEC-005 Step 10 does not edit this class again.

    Return 404 for another user's resource in the handler. Do not reveal that it exists.

14. Add rate limiting when `API07.RATE = "Yes"`. The limiter runs after authentication (step 1), so it reads the user. Partition by the `sub` claim, and by IP address for anonymous callers. The health endpoints (`/health/live` and `/health/ready`) are exempt: a request whose path starts with `/health/` gets `RateLimitPartition.GetNoLimiter`, so that a probe is never rejected with 429. Read limits from configuration. `User.Identity.Name` is null with raw token claims, so use `User.FindFirst("sub")`. `OnRejected` writes the `ProblemDetails` body through `IProblemDetailsService` (API-11). (Item 14)

    ```csharp
    services.AddRateLimiter(_ => { });
    services.AddOptions<RateLimiterOptions>()
        .Configure<IOptions<RateLimitSettings>>((o, settings) =>
        {
            var limits = settings.Value;
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                ctx.Request.Path.StartsWithSegments("/health")
                    ? RateLimitPartition.GetNoLimiter("health")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        ctx.User.FindFirst("sub")?.Value ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = limits.Permits, Window = TimeSpan.FromSeconds(limits.WindowSeconds) }));
            o.OnRejected = async (ctx, _) =>
            {
                var http = ctx.HttpContext;
                http.Response.Headers.RetryAfter = limits.WindowSeconds.ToString(CultureInfo.InvariantCulture);
                await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests, Title = "Too many requests" },
                });
            };
        });
    ```

15. Add a cross-origin policy when `API07.CORS = "Yes"`. Read the allowed origins from configuration. Never call `AllowAnyOrigin` together with `AllowCredentials`. (Item 15)

    ```csharp
    services.AddCors(o => o.AddPolicy("Default", p =>
        p.WithOrigins(cors.AllowedOrigins).AllowAnyHeader().AllowAnyMethod()));
    ```

### Observability

16. Configure Serilog once, in the extension method `AddApiLogging(this WebApplicationBuilder builder)` in `src/<Root>.Api/Logging/LoggingExtensions.cs`, which calls `builder.Host.UseSerilog(...)` (step 17). `Program.cs` calls only `builder.AddApiLogging()`. Application code uses `ILogger<T>` only. Use message templates with named values. (Item 16)

17. Write JSON logs outside Development with a custom `ITextFormatter`, `JsonLogFormatter` (`src/<Root>.Api/Logging/JsonLogFormatter.cs`), that writes exactly these eight fields: `timestamp` (UTC, ISO 8601), `level`, `message` (rendered), `correlationId`, `traceId`, `userId`, `environment` and `version`. It writes `null` for a field the event does not have, and adds `exception` when there is one. `Serilog.Formatting.Compact` is not used: its `CompactJsonFormatter` writes `@t` and `@l`, not these names. (Item 17)

    ```csharp
    internal sealed class JsonLogFormatter : ITextFormatter
    {
        private static readonly string[] StandardFields = ["correlationId", "traceId", "userId", "environment", "version"];

        public void Format(LogEvent logEvent, TextWriter output)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                writer.WriteString("timestamp", logEvent.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
                writer.WriteString("level", logEvent.Level.ToString());
                writer.WriteString("message", logEvent.RenderMessage(CultureInfo.InvariantCulture));
                foreach (var field in StandardFields)
                {
                    if (logEvent.Properties.TryGetValue(field, out var v))
                        writer.WriteString(field, v is ScalarValue { Value: string s } ? s : v.ToString().Trim('"'));
                    else
                        writer.WriteNull(field);
                }
                if (logEvent.Exception is not null) writer.WriteString("exception", logEvent.Exception.ToString());
                writer.WriteEndObject();
            }
            output.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
        }
    }
    ```

    Configure Serilog in `AddApiLogging`. Set `Microsoft` and `System` to `Warning`. Also set the logger `Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware` to `Fatal` (as in the code below): the framework exception middleware logs every unhandled exception again after `GlobalExceptionHandler` has logged it (step 3), and a failed request must produce one error log entry only (OBS-02). Add the sample log line to the README section "Sample log line" (SPEC-002 Step 9 table). to the README section "Sample log line" (SPEC-002 Step 9 table).

    ```csharp
    public static WebApplicationBuilder AddApiLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", LogEventLevel.Fatal)
        .Enrich.FromLogContext()
        .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
        .Enrich.WithProperty("environment", ctx.HostingEnvironment.EnvironmentName)
        .Enrich.WithProperty("version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
        .Destructure.With<SensitiveDataDestructuringPolicy>()
        .WriteTo.Console(ctx.HostingEnvironment.IsDevelopment()
            ? new MessageTemplateTextFormatter("{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
            : new JsonLogFormatter()));
        return builder;
    }
    ```

    Put `correlationId`, `traceId` and `userId` on every log event with an `ILogEventEnricher`, `RequestContextEnricher` (`src/<Root>.Api/Logging/RequestContextEnricher.cs`). It reads the correlation id from `HttpContext.Items`, the trace id from `Activity.Current`, and the user id from the `sub` claim, and adds each only when it has a value:

    ```csharp
    internal sealed class RequestContextEnricher(IHttpContextAccessor? accessor) : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory factory)
        {
            var http = accessor?.HttpContext;
            Add(logEvent, factory, "correlationId", http?.Items[CorrelationMiddleware.Header] as string);
            Add(logEvent, factory, "traceId", Activity.Current?.TraceId.ToString());
            Add(logEvent, factory, "userId", http?.User.FindFirst("sub")?.Value);
        }

        private static void Add(LogEvent e, ILogEventPropertyFactory f, string name, string? value)
        {
            if (value is not null) e.AddPropertyIfAbsent(f.CreateProperty(name, value));
        }
    }
    ```

    Register `AddHttpContextAccessor()` in `AddApi`.

    The tests that capture log events (OBS-02, SEC-05) read events from one shared sink, because Serilog keeps one static logger per host. Test classes must not run in parallel. SPEC-001 Step 8 creates `tests/<Root>.IntegrationTests/AssemblyInfo.cs` with `[assembly: CollectionBehavior(DisableTestParallelization = true)]` for this reason. Do not remove it.

18. Mask sensitive data (item 18) with one own `IDestructuringPolicy`, `SensitiveDataDestructuringPolicy` (`src/<Root>.Api/Logging/SensitiveDataDestructuringPolicy.cs`), registered with `.Destructure.With<...>()` (step 17). It applies to types of the solution's own namespace (the `<Root>` prefix) and replaces the value of every property whose name contains `password`, `secret`, `token`, `authorization`, `apikey`, `email`, `phone`, `cardnumber` or `iban` (case-insensitive) with `***`. No package is added: `Serilog.Enrichers.Sensitive` is not used. Do not log request or response bodies. Never write `Authorization` and `Cookie` header values to the logs.

    The `[NotNullWhen(true)]` attribute (namespace `System.Diagnostics.CodeAnalysis`) is required: the interface declares `result` as not null when the method returns true, and without the attribute the build fails with CS8767 under strict nullability.

    ```csharp
    internal sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
    {
        private static readonly string[] SensitiveNames =
            ["password", "secret", "token", "authorization", "apikey", "email", "phone", "cardnumber", "iban"];

        public bool TryDestructure(object value, ILogEventPropertyValueFactory factory, [NotNullWhen(true)] out LogEventPropertyValue? result)
        {
            var type = value.GetType();
            if (type.Namespace is null || !type.Namespace.StartsWith("<Root>.", StringComparison.Ordinal))
            {
                result = null;
                return false;
            }
            var properties = type.GetProperties()
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => new LogEventProperty(p.Name,
                    SensitiveNames.Any(s => p.Name.Contains(s, StringComparison.OrdinalIgnoreCase))
                        ? new ScalarValue("***")
                        : factory.CreatePropertyValue(p.GetValue(value), destructureObjects: true)));
            result = new StructureValue(properties, type.Name);
            return true;
        }
    }
    ```

    When HTTP logging is added, log only `RequestPropertiesAndHeaders | ResponsePropertiesAndHeaders`, and leave the `Authorization` and `Cookie` headers out of `RequestHeaders` (the default redacts them).

19. Add readiness health checks (`O04`). The liveness endpoint already exists in its final form (SPEC-002 Step 7). Do not change it. Add only the readiness endpoint beside it, with the tag `ready`. SPEC-004 adds the database check with that tag. (Item 19)

    ```csharp
    services.AddHealthChecks();   // no check yet; SPEC-004 adds the database check with the tag "ready"
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = c => c.Tags.Contains("ready"),
        ResponseWriter = WriteReadinessAsync,
    }).AllowAnonymous();
    ```

    `WriteReadinessAsync` and `IsInternal` are two methods of one static class, `ReadinessWriter` (`src/<Root>.Api/Health/ReadinessWriter.cs`). `WriteReadinessAsync` writes JSON. It writes only `{ "status": "<Healthy|Degraded|Unhealthy>" }` to external callers. It writes the status and one entry per check (name, status, description) to internal callers. A caller is internal when its remote address is null, a loopback address, or a private IPv4 address (10.0.0.0/8, 172.16.0.0/12 or 192.168.0.0/16, after mapping an IPv4-mapped IPv6 address to IPv4). Every other address is external.

    ```csharp
    private static bool IsInternal(IPAddress? address)
    {
        if (address is null || IPAddress.IsLoopback(address)) return true;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168));
    }
    ```

20. Add OpenTelemetry (`O02`) with incoming HTTP and outgoing HTTP instrumentation. This pass does not add database instrumentation: SPEC-004 adds the `OpenTelemetry.Instrumentation.EntityFrameworkCore` package (a beta release, see Packages) and the call `.AddEntityFrameworkCoreInstrumentation()` to this setup. The OTLP exporter is on only when the `OTEL_EXPORTER_OTLP_ENDPOINT` setting has a value. Without it no exporter is added, so a local run and a test run make no network call. (Item 20)

    ```csharp
    services.AddOpenTelemetry()
        .ConfigureResource(r => r.AddService("<Root>.Api"))
        .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation())
        .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation());

    services.ConfigureOpenTelemetryTracerProvider((sp, t) =>
    {
        if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            t.AddOtlpExporter();
    });
    services.ConfigureOpenTelemetryMeterProvider((sp, m) =>
    {
        if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            m.AddOtlpExporter();
    });
    ```

21. Set the shutdown timeout and require cancellation tokens. (Item 21)

    ```csharp
    builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(shutdown.TimeoutSeconds));
    ```

    Add to `.editorconfig` a rule that fails the build when a token is not forwarded.

    ```text
    dotnet_diagnostic.CA2016.severity = error
    ```

### Conditional items

22. Idempotency (`API07.IDEM = "Yes"`). Write `IdempotencyFilter` (`src/<Root>.Api/Http/IdempotencyFilter.cs`) as an endpoint filter for POST endpoints that carry `IdempotentMetadata` (a marker class in `IdempotentMetadata.cs`, added to the create endpoint with `.WithMetadata(new IdempotentMetadata())`). The `Idempotency-Key` header is optional. A request without the header runs normally and nothing is stored. A request with the header follows the rules below.

    The filter needs the request body after the model binder has read it, to hash it. So a small middleware, `RequestBufferingMiddleware` (`src/<Root>.Api/Http/RequestBufferingMiddleware.cs`), calls `context.Request.EnableBuffering()` for a POST request that carries the `Idempotency-Key` header. The filter reads the body, then sets `Request.Body.Position = 0`. The middleware runs after `UseAuthorization` and before the endpoint (step 1).

    ```csharp
    public sealed class RequestBufferingMiddleware(RequestDelegate next)
    {
        public Task InvokeAsync(HttpContext context)
        {
            if (HttpMethods.IsPost(context.Request.Method) && context.Request.Headers.ContainsKey("Idempotency-Key"))
            {
                context.Request.EnableBuffering();
            }
            return next(context);
        }
    }
    ```

    Read the `Idempotency-Key` header. Scope the key to the calling user: the stored key is `{ICurrentUser.Id}:{header value}`. Store the key, a SHA-256 hash of the method, path and body, and the response for 24 hours in the table from SPEC-004. A replay returns the stored response (status, `Content-Type`, `Location`, `ETag` and body) and adds the header `Idempotent-Replayed: true`. A different body returns 422 and a concurrent duplicate returns 409, both as `ProblemDetails` returned directly with `Results.Problem` (no exception type, see step 3). The filter runs outside the envelope filter (step 4): it captures the final response by writing the inner result to a memory stream, stores it only when the status is 2xx, and writes it back through a `StoredResponseResult` (`src/<Root>.Api/Http/StoredResponseResult.cs`). Add the filter to the endpoint group of the module (`group.AddEndpointFilter<IdempotencyFilter>()`), never to a single endpoint, and only the endpoints that carry `IdempotentMetadata` use it; the filter passes every other request through. The store interface and record are in `src/<Root>.Application/Common/IdempotencyContracts.cs` (item 22):

    ```csharp
    public sealed record IdempotencyRecord(
        string Key, string RequestHash, bool Completed, int StatusCode,
        string? ContentType, string? Location, string? ETag, string? Body, DateTimeOffset ExpiresAt);

    public interface IIdempotencyStore
    {
        Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken);
        Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken);
        Task CompleteAsync(string key, int statusCode, string? contentType, string? location, string? eTag, string? body, CancellationToken cancellationToken);
        Task DeleteAsync(string key, CancellationToken cancellationToken);
    }
    ```

    The flow: call `GetAsync`. A row with another hash returns 422. A completed row with the same hash is replayed. An in-progress row returns 409. With no row, call `TryBeginAsync` (it inserts an in-progress row and returns `false` when the key already exists, which returns 409), run the endpoint, and call `CompleteAsync` for a 2xx response. For any other status, or when the endpoint throws, call `DeleteAsync` so that the client can retry. `GetAsync` and `TryBeginAsync` treat a row whose `ExpiresAt` has passed as absent and delete it, so no separate clean-up job exists. (Item 22)

23. Service authentication (`I03` is not "Not needed"). Register the mechanism from `I03`. Read credentials from the secret store. Add one policy per service scope. A call without credentials returns 401. (Item 23)

24. Tenancy (`I04` is not "No"). Read the tenant from a validated token claim through an `ITenantAccessor` in the Application layer. Never read it from a request header. (Item 24)

25. Audit trail (`SEC04 = "Yes"`). Define `IAuditWriter` in the Application layer. SPEC-004 adds the store. (Item 25)

26. Contract-first (`API09` is contract-first). Keep `openapi.yaml` in the repository root. Generate server types from it at build time, and add a CI step that fails when the generated document and the file differ. (Item 26)

    ```yaml
    - name: Check the OpenAPI document
      run: dotnet build && git diff --exit-code openapi.yaml
    ```

## Pass order and builds

The passes are written in order. Each pass builds and runs its own checks. Only the checks that need the finished data model or a database wait until the last code pass (SPEC-005) is written and the migrations exist (SPEC-004 Step 10). No check in this list needs a database. The readiness part of OBS-04 (SPEC-003 spec, Done-when item 17) needs the database check, so it waits for SPEC-004. Do not run `dotnet ef` in this pass.

The integration tests of this pass (`PipelineTests.cs` and the other test files that `file-map.md` lists for SPEC-003) need `ApiFactory`, a `Support/` file that `file-map.md` lists for SPEC-005. Write the test files in this pass, and write `ApiFactory.cs` and `TestClient.cs` in SPEC-005 Step 12 as the map says. Until then the integration test project does not compile. In SPEC-003 to SPEC-005 build the four `src/` projects and the unit test project per pass (`dotnet build src/<Root>.Api`). The checks of this list that run through `ApiFactory` (checks 3 to 9, 11, 14 and 15) run after SPEC-005 Step 12, together with the whole-solution `dotnet build` and `dotnet test`.

## Checks

Run these from the repository root. Each must pass.

1. `dotnet build` finishes with 0 warnings and 0 errors.
2. `dotnet format --verify-no-changes` passes.
3. A request to `/api/v1/<unknown>` with a valid token (from the development token endpoint) returns 404 in the error format with `traceId` and `correlationId` (API-06). The same request without a token returns 401, because the fallback policy requires authentication for every request, including a route that does not exist. Use an authenticated client for this check. A request with a method or media type the route does not accept (405, 415) also returns 401 without a token, for the same reason; send a valid token to see 405 or 415.
4. A response carries the `api-supported-versions` header (API-02).
5. A request without a token to a protected route returns 401, and an expired or wrong-audience token returns 401 (SEC-01).
6. A test that exceeds the rate limit gets 429 with `Retry-After` (API-11). The same burst of requests to `/health/live` never returns 429.
7. A request with an unlisted origin gets no `Access-Control-Allow-Origin` header (API-12).
8. An oversized body returns 413, and the security headers are present (API-13).
9. A thrown test exception returns 500 with a safe body and writes one error log entry (API-07).
10. The README sample log line shows all eight fields (OBS-03).
11. A request with the correlation header returns the same value in the response header and in the log entries (OBS-02).
12. No `Console.Write` and no direct `Serilog.Log` call exists outside `Program.cs` (OBS-01).
13. Remove a cancellation token from one async call. `dotnet build` fails (OBS-06).
14. A test that logs an object with an email address shows a mask in the output (SEC-05).
15. `/swagger/index.js` returns 200 and contains the path of each OpenAPI document, for example `/openapi/v1.json` (API-03).

## Done when

All items in the "Done when" list of the language-neutral spec pass.
