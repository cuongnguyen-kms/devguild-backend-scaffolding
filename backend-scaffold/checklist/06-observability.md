# Area 6: Observability

This file holds checklist items OBS-01 to OBS-06. Most items always apply. `OBS-05` depends on a choice. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `OBS-01` Has logging service interface

- Level: MUST
- Trigger: Always
- Requirement: Application code logs only through the logging interface. The provider (O01) is configured once at startup. Log messages use structured templates, not string interpolation.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  public class ProductService(ILogger<ProductService> logger) {
    // logger.LogInformation("Product {ProductId} created", product.Id);
  }
  // Serilog configured only in Program.cs
  ```

- How to verify: No direct provider or console calls exist outside startup code.

### `OBS-02` Has correlation ID in every log

- Level: MUST
- Trigger: Always
- Requirement: Middleware reads the O03 header or generates an ID. It adds the ID to the log scope, returns it in the response, forwards it on outbound HTTP calls and messages, and includes it in error responses.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  // X-Correlation-ID: c-7f3a... (request) -> same value in response header
  using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
  // CorrelationIdDelegatingHandler adds the header to HttpClient calls
  ```

- How to verify: A test sends an ID in the request. The same ID appears in the response header and in the log entries.

### `OBS-03` Has structured JSON logs

- Level: MUST
- Trigger: Always
- Requirement: Outside Development, logs are written as JSON. Each entry has these standard fields: timestamp, level, message, correlationId, traceId, userId, environment and version. Framework noise is logged at Warning level.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  {"@t":"2026-11-02T08:15:00Z","@l":"Information","@mt":"Product {ProductId} created","ProductId":"0190...","CorrelationId":"c-7f3a..."}
  ```

- How to verify: A sample log line in the README shows all the fields.

### `OBS-04` Has health checks

- Level: MUST
- Trigger: Always
- Requirement: Health endpoints follow O04: liveness (process only) and readiness (database and other dependencies). Detailed output is only for internal callers.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddHealthChecks().AddNpgSql(connectionString, tags: ["ready"]);
  app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
  app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });
  ```

- How to verify: With the database down, the readiness endpoint returns 503 and the liveness endpoint returns 200.

### `OBS-05` Has tracing and metrics

- Level: MUST
- Trigger: `O02` is not "None for now"
- Requirement: O02 instrumentation covers incoming HTTP calls, outgoing HTTP calls and database calls. Settings configure the exporter.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddOpenTelemetry()
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddOtlpExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddRuntimeInstrumentation());
  ```

- How to verify: One request shows a trace with HTTP and database spans.

### `OBS-06` Has graceful shutdown and cancellation

- Level: MUST
- Trigger: Always
- Requirement: A cancellation token is passed through every async call. A shutdown timeout is configured. In-flight work completes or stops safely.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(30));
  .editorconfig: dotnet_diagnostic.CA2016.severity = error
  ```

- How to verify: The build fails when a cancellation token is not forwarded.
