# Area 5: Background Work and Integrations

This file holds checklist items INT-01 to INT-08. Each item depends on a choice (B01 to B08). See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Where the items are built

Build every applicable item after SPEC-005 and before the compliance report (see `../standard/specs/index.md`, "Integration items").

| Item | Interface lives in | Implementation lives in | Settings section | Registered in |
|---|---|---|---|---|
| INT-01 | Application (job interface) | Infrastructure (worker and sample job) | `Worker` | Infrastructure registration entry point |
| INT-02 | Application (publisher and consumer interfaces) | Infrastructure | `Messaging` | Infrastructure registration entry point |
| INT-03 | Application (client interface) | Infrastructure (typed client), a fake in the test projects | `ExternalReference` | Infrastructure registration entry point |
| INT-04 | Application (cache interface) | Infrastructure | `Cache` | Infrastructure registration entry point |
| INT-05 | Application (storage interface) | Infrastructure | `Storage` | Infrastructure registration entry point |
| INT-06 | Application (sender interface) | Infrastructure | `Notifications` | Infrastructure registration entry point |
| INT-07 | not applicable | Api (the real-time endpoint) | `Realtime` | Api registration entry point |
| INT-08 | Application (one interface per cloud use) | Infrastructure | one section per cloud service | Infrastructure registration entry point |

### `INT-01` Has background worker configured

- Level: MUST
- Trigger: `B01` is not "None"
- Requirement: A worker per B01 with a sample job. Each run has its own dependency scope and logs the correlation ID. The job has a retry limit. The worker stops cleanly on shutdown.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  public class CleanupWorker(IServiceScopeFactory f, ILogger<CleanupWorker> log) : BackgroundService {
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
      using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
      while (await timer.WaitForNextTickAsync(stoppingToken)) { using var scope = f.CreateScope(); ... }
    }
  }
  ```

- How to verify: The worker logs a run. The application shuts down within the timeout.

### `INT-02` Has queue / messaging adapter

- Level: MUST
- Trigger: `B02` is not "None"
- Requirement: A publisher and a consumer sit behind an application interface (B02). The message envelope holds messageId, correlationId, type, version and occurredAt. The consumer is idempotent. A dead-letter queue exists. A local emulator is available.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  IMessagePublisher.PublishAsync(new ProductCreated(id), ct) -> SqsMessagePublisher
  LocalStack SQS in docker-compose.yml
  ```

- How to verify: The same message delivered twice is processed once.

### `INT-03` Has integration to external system

- Level: MUST
- Trigger: `B03` is not "None"
- Requirement: A typed HTTP client sits behind an interface. Base URL and credentials come from configuration. The client sets a timeout, retries only safe calls and uses a circuit breaker. Provider errors map to application errors. A fake implementation exists for tests.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddHttpClient<IPaymentGateway, PaymentGatewayClient>(c =>
    c.BaseAddress = new Uri(config["Payment:BaseUrl"]!))
    .AddStandardResilienceHandler();
  ```

- How to verify: An integration test with a fake server covers success, error and timeout.

### `INT-04` Has cache adapter

- Level: MUST
- Trigger: `B04` is not "None"
- Requirement: The cache sits behind an interface (B04). Every entry has an explicit time to live. Keys use the format `{module}:{entity}:{id}`. A write invalidates the entry.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  await cache.GetOrCreateAsync($"products:{id}", ct => repo.GetByIdAsync(id, ct),
    new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(5) });
  // Redis via AddStackExchangeRedisCache
  ```

- How to verify: An update invalidates the cached value.

### `INT-05` Has object storage adapter

- Level: MUST
- Trigger: `B05` is not "None"
- Requirement: A file-storage interface has the B05 implementation. Buckets are private. Downloads use short-lived pre-signed URLs after authorization. Uploads check size and type.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  IFileStorage.UploadAsync(stream, key, ct) -> S3FileStorage
  MinIO / LocalStack S3 in docker-compose.yml
  ```

- How to verify: A user cannot get a URL for another user's file.

### `INT-06` Has notification adapter

- Level: SHOULD
- Trigger: `B06` is not "None"
- Requirement: A notification sender exists per channel (B06). A background job sends the notifications. Templates live outside code. Failures are retried without blocking the request.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  INotificationSender.SendAsync(new EmailMessage(to, "OrderConfirmed", model), ct)
  Mailpit as local SMTP in docker-compose.yml
  ```

- How to verify: The request succeeds even when the provider is down.

### `INT-07` Has real-time support

- Level: MUST
- Trigger: `B07` is not "None"
- Requirement: The B07 endpoint is authenticated. Events are filtered by user or tenant. A backplane is used when more than one instance runs.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  app.MapHub<NotificationsHub>("/hubs/notifications").RequireAuthorization();
  ```

- How to verify: A client receives only its own events.

### `INT-08` Has cloud integrations behind application interfaces

- Level: MUST
- Trigger: `B08` is not "None"
- Requirement: Cloud SDKs (B08) are used only in the infrastructure layer, behind interfaces. When Development reads a cloud service, it uses a local emulator endpoint. When Development reads no cloud service (for example the secret store is read outside Development only), this part is satisfied and you record it as such in the compliance report.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Application: IFileStorage, IMessagePublisher
  Infrastructure: S3FileStorage, SqsMessagePublisher (AWSSDK.*)
  Development: ServiceURL = http://localhost:4566 (LocalStack)
  ```

- How to verify: The application layer has no cloud SDK reference. Every cloud use in Development points to an emulator, or there is none.
