# Area 3: Security and Identity

This file holds checklist items SEC-01 to SEC-08. Some items always apply and some depend on choices. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `SEC-01` Has authentication configured

- Level: MUST
- Trigger: `I01` is not "No user login"
- Requirement: Authentication follows I01. With "Pluggable", token validation is configured from settings (authority, audience) so any OIDC provider can be plugged in. Production must set a concrete provider. All endpoints require authentication by default.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  services.AddAuthentication().AddJwtBearer(o => {
    o.Authority = config["Auth:Authority"];
    o.Audience  = config["Auth:Audience"];
  });
  // Local dev tokens: dotnet user-jwts create --role admin
  ```

- How to verify: A request with no token returns 401. A request with an expired token or a token for the wrong audience returns 401.

### `SEC-02` Has authorization configured

- Level: MUST
- Trigger: `I02` is not "None (public API)"
- Requirement: Authorization follows I02. The fallback policy requires an authenticated user. Permissions are defined as constants in one place, with one policy per permission. Handlers check resource ownership or tenant.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
  public static class Permissions { public const string ProductsWrite = "products:write"; }
  app.MapPost(...).RequireAuthorization(Permissions.ProductsWrite);
  ```

- How to verify: A request without the permission returns 403. A request for another user's resource returns 404.

### `SEC-03` Has service-to-service authentication

- Level: MUST
- Trigger: `I03` is not "Not needed"
- Requirement: Trusted callers authenticate with the I03 mechanism. Credentials come from the secret store. Scopes follow least privilege.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Client credentials token with scope 'orders.read' validated by a separate policy
  ```

- How to verify: A call without service credentials returns 401.

### `SEC-04` Has secrets outside source code in deployed environments

- Level: MUST
- Trigger: Always
- Requirement: Deployed environments read secrets from SEC03. Configuration files for Staging and Production contain no secret values.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  builder.Configuration.AddSecretsManager(...); // AWS Secrets Manager
  // appsettings.Production.json has no passwords or keys
  ```

- How to verify: A scan of the repository and of the image finds no secrets.

### `SEC-05` Has sensitive data masked in logs

- Level: MUST
- Trigger: Always
- Requirement: Passwords, tokens, Authorization headers and personal data fields are never logged in clear text. Request and response bodies are not logged by default.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  Serilog destructuring policy masks Password, Email, CardNumber
  HTTP logging excludes Authorization and Cookie headers
  ```

- How to verify: A test logs an object that holds an email address. The output shows `***` in its place.

### `SEC-06` Has tenant isolation

- Level: MUST
- Trigger: `I04` is not "No"
- Requirement: The tenant comes from a validated token claim, never from a client header. Every query, cache key, file path and background job is scoped to the tenant.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  modelBuilder.Entity<Product>().HasQueryFilter(p => p.TenantId == _tenant.Id);
  // tenant_id claim -> ITenantContext (scoped)
  ```

- How to verify: Tenant A cannot read, update or list data of tenant B.

### `SEC-07` Has audit trail

- Level: MUST
- Trigger: `SEC04 = "Yes"`
- Requirement: Audit events record actor, action, entity, entity ID, time, outcome and correlation ID. They are written in the same transaction as the change. The audit store is append-only.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  SaveChangesInterceptor writes AuditEvent rows for Product create / update / delete
  ```

- How to verify: An integration test finds the audit row after an update.

### `SEC-08` Has dependency and secret scanning

- Level: MUST
- Trigger: Always
- Requirement: CI checks for vulnerable packages and leaked secrets. A High or Critical finding fails the build (production security gate).
- Example (C# / ASP.NET Core, illustrative):

  ```text
  dotnet list package --vulnerable --include-transitive
  gitleaks GitHub Action
  Dependabot weekly updates
  ```

- How to verify: CI fails on a known vulnerable package. When the secret scanner is not installed, follow item 3 of "When a check cannot run as written" in `index.md`.
