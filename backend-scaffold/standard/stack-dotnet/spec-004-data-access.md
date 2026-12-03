# SPEC-004 (C# / ASP.NET Core): Data Access

ID: SPEC-004
Implements: `../specs/spec-004-data-access.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET packages, code and commands for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass or choice.

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Migration-Name>` | one PascalCase name | `InitialCreate` |
| `<root-lowercase-hyphen>` | `<Root>` in lowercase, dots replaced by hyphens | `acme-orders` |
| `<Module>` | first module in `A02`, singular PascalCase | `Product` |

## Packages

```bash
dotnet add src/<Root>.Infrastructure package Microsoft.EntityFrameworkCore
dotnet add src/<Root>.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add src/<Root>.Infrastructure package AspNetCore.HealthChecks.NpgSql
dotnet add src/<Root>.Infrastructure package OpenTelemetry.Instrumentation.EntityFrameworkCore
dotnet add src/<Root>.Api package Microsoft.EntityFrameworkCore.Design
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 10.0.15
```

Move every package version to `Directory.Packages.props`. SDK 10 writes the tool manifest to `dotnet-tools.json` at the repository root (not `.config/`). Commit it. It pins `dotnet-ef` to the same major version as the EF Core packages (10.0.15 in the proven run). `dotnet tool install dotnet-ef` with no version installs a different major version, so always give `--version`. Domain and Application reference no EF Core package. For another `D01` provider, replace the Npgsql packages with the provider package and ask the user to confirm.

## Steps

1. Add the database settings (item 1). Create `DatabaseSettings` in `src/<Root>.Infrastructure/Settings/DatabaseSettings.cs` with `Provider`, `ConnectionString` and `CommandTimeoutSeconds`. Bind and validate it as in SPEC-002. Choose the provider in one switch inside `AddInfrastructure`. No provider type appears outside the Infrastructure project.

   Set the placeholder connection string in the same command as every `dotnet ef` command, because `dotnet ef` starts the application host and settings validation fails without it (`ValidateOnStart`). A variable set on a separate line is not seen by the command in a new shell call. Use the value that matches `.env.example`. In bash, put the variable before the command:

   ```bash
   Database__ConnectionString="Host=localhost;Database=design;Username=app;Password=design" dotnet ef migrations list --project src/<Root>.Infrastructure --startup-project src/<Root>.Api
   ```

   In PowerShell, set the variable and run the command on one line:

   ```powershell
   $env:Database__ConnectionString = "Host=localhost;Database=design;Username=app;Password=design"; dotnet ef migrations list --project src/<Root>.Infrastructure --startup-project src/<Root>.Api
   ```

   The value is a placeholder: `dotnet ef migrations add` does not connect. `dotnet ef database update` needs the real value.

   ```csharp
   services.AddDbContext<AppDbContext>((sp, options) =>
   {
       var db = sp.GetRequiredService<IOptions<DatabaseSettings>>().Value;
       switch (db.Provider)
       {
           case "PostgreSQL":
               options.UseNpgsql(db.ConnectionString, o => o.CommandTimeout(db.CommandTimeoutSeconds));
               break;
           default:
               throw new InvalidOperationException($"Unsupported database provider '{db.Provider}'.");
       }
   });
   ```

2. Add the local database (item 2, `DEV01`). Create `docker-compose.yml` at the repository root. Read the password from `.env`. Add the connection string keys to `.env.example`. Pin the image to `postgres:17`: do not use `latest` or a bare `postgres`. The database name is `<root-lowercase-hyphen>` (for example `acme-orders`), the same name that SPEC-006 uses for the container image.

   ```yaml
   services:
     db:
       image: postgres:17
       environment:
         POSTGRES_DB: <root-lowercase-hyphen>
         POSTGRES_USER: app
         POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
       ports:
         - "5432:5432"
       volumes:
         - db-data:/var/lib/postgresql/data
       healthcheck:
         test: ["CMD-SHELL", "pg_isready -U app"]
         interval: 5s
         retries: 10
   volumes:
     db-data:
   ```

   ```bash
   docker compose up -d
   ```

3. Add the readiness check (item 3). Tag it `ready` so that the endpoint from SPEC-003 includes it.

   ```csharp
   services.AddHealthChecks()
       .AddNpgSql(
           sp => sp.GetRequiredService<IOptions<DatabaseSettings>>().Value.ConnectionString,
           name: "database",
           tags: ["ready"]);
   ```

   Use the factory overload (the first argument is a function of the service provider). The overload that takes the connection string reads the settings at registration time, before they are bound.

4. Write the base entity in `src/<Root>.Domain/Common/BaseEntity.cs` (item 4). Use a UUID v7 ID (`D04`), audit columns (`D06`), hard delete (`D05`) and a row version token (`D07`). Domain holds plain properties only.

   ```csharp
   public abstract class BaseEntity
   {
       public Guid Id { get; protected set; } = Guid.CreateVersion7();
       public DateTimeOffset CreatedAt { get; set; }
       public string? CreatedBy { get; set; }
       public DateTimeOffset? UpdatedAt { get; set; }
       public string? UpdatedBy { get; set; }
       public uint Version { get; set; }
   }
   ```

   If `D04`, `D05`, `D06` or `D07` has another answer, change the matching property. For soft delete add `IsDeleted` and a global query filter. For another provider use a `byte[]` token with `[Timestamp]`.

5. Fill audit columns and the token in `AppDbContext` (item 4). Override `SaveChangesAsync`. Read the user from an `ICurrentUser` interface. Declare it in `src/<Root>.Application/Common/Abstractions.cs` with one member, `string Id`. Implement it in `src/<Root>.Api/Http/HttpCurrentUser.cs` as `HttpCurrentUser`, which reads the `sub` claim from `IHttpContextAccessor`, and register it in `AddApi` (`AddHttpContextAccessor` and `AddScoped<ICurrentUser, HttpCurrentUser>`). When there is no user (a seeder, a migration, a background worker), `Id` returns `system`.

   ```csharp
   public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
   {
       var now = timeProvider.GetUtcNow();
       foreach (var entry in ChangeTracker.Entries<BaseEntity>())
       {
           if (entry.State == EntityState.Added)
           {
               entry.Entity.CreatedAt = now;
               entry.Entity.CreatedBy ??= currentUser.Id;
           }
           else if (entry.State == EntityState.Modified)
           {
               entry.Entity.UpdatedAt = now;
               entry.Entity.UpdatedBy = currentUser.Id;
           }
       }
       return base.SaveChangesAsync(cancellationToken);
   }
   ```

   Map the token in a base configuration: `builder.Property(e => e.Version).IsRowVersion();`. With Npgsql this maps to the `xmin` system column.

   The audit fill sets `CreatedBy` only when it is empty. A seeder sets it before the save (Step 11); every other insert takes it from `ICurrentUser`.

6. Write the shared data-access base (item 5). Define the interface in `src/<Root>.Application/Common/IRepository.cs` and the implementation in `src/<Root>.Infrastructure/Persistence/EfRepository.cs`. Put `AppDbContext` in `src/<Root>.Infrastructure/Persistence/AppDbContext.cs` and the base entity mapping in `src/<Root>.Infrastructure/Persistence/BaseEntityMapping.cs`. Every method takes a `CancellationToken`. No feature query goes here.

   ```csharp
   public interface IRepository<T> where T : BaseEntity
   {
       Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
       Task<PagedResult<T>> ListAsync(PagedQuery query, CancellationToken cancellationToken);
       Task AddAsync(T entity, CancellationToken cancellationToken);
       void Update(T entity);
       void Delete(T entity);
       Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
   }
   ```

   Implement it as `EfRepository<T>` over `AppDbContext`. Register it as an open generic: `services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>))`. Unit tests replace `IRepository<T>` with a NSubstitute double.

7. Add the unit of work (item 6). Declare `IUnitOfWork` in `src/<Root>.Application/Common/Abstractions.cs`.

   ```csharp
   public interface IUnitOfWork
   {
       Task<int> SaveChangesAsync(CancellationToken cancellationToken);
   }
   ```

   `AppDbContext` is the unit of work. It implements `IUnitOfWork`. Write no other implementation. Register it with `services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>())`.

8. Map a stale update to 409 (item 7). Catch `DbUpdateConcurrencyException` in `AppDbContext.SaveChangesAsync`, and throw the Application `ConflictException`. The error handler from SPEC-003 returns 409.

9. Map a unique violation to 409 (item 8). Catch `DbUpdateException` whose inner `PostgresException.SqlState` is `23505`, and throw `ConflictException`. Keep the provider type inside the Infrastructure project.

10. Add migrations (item 9). Keep them in `src/<Root>.Infrastructure/Migrations/` and commit them. The file names are fixed (`file-map.md`, "Migrations"). Create them after the last code pass (SPEC-005), because the migration tool needs the finished model (see "Pass order and builds" below). Create them in this order, each in the same command as the placeholder connection string (Step 1). Each command writes the files `<timestamp>_<Name>.cs` and `<timestamp>_<Name>.Designer.cs`, and updates `AppDbContextModelSnapshot.cs`. The timestamp comes from the clock. Do not rename a migration file.

    1. `InitialCreate`: the base state with no sample tables.
    2. `AddIdempotencyRecords`: the idempotency table, only when `API07.IDEM = "Yes"` (Step 13).
    3. `Add<Module>`: the sample resource table (SPEC-005 Step 3). For the example the name is `AddProduct`.

    ```bash
    Database__ConnectionString="Host=localhost;Database=design;Username=app;Password=design" dotnet ef migrations add InitialCreate --project src/<Root>.Infrastructure --startup-project src/<Root>.Api --output-dir Migrations
    ```

    The model already holds every entity when you create the migrations, so generate them in stages. Exclude the later entities from the model with a temporary switch: wrap their `DbSet` and configuration in `if (!Staged)`, where `Staged` reads the environment variable `MIGRATION_STAGE` (`1` for `InitialCreate`, `2` for `AddIdempotencyRecords`, unset for the full model). Set `MIGRATION_STAGE` in the same command as `dotnet ef`, together with the connection string. In bash:

    ```bash
    MIGRATION_STAGE=1 Database__ConnectionString="Host=localhost;Database=design;Username=app;Password=design" dotnet ef migrations add InitialCreate --project src/<Root>.Infrastructure --startup-project src/<Root>.Api --output-dir Migrations
    ```

    In PowerShell, on one line:

    ```powershell
    $env:MIGRATION_STAGE = "1"; $env:Database__ConnectionString = "Host=localhost;Database=design;Username=app;Password=design"; dotnet ef migrations add InitialCreate --project src/<Root>.Infrastructure --startup-project src/<Root>.Api --output-dir Migrations
    ```

    Use `MIGRATION_STAGE` `1` for the first migration and `2` for the second. For the third, leave the variable out (in PowerShell run `Remove-Item Env:MIGRATION_STAGE` first, in the same line). Remove the switch before you commit, and check that `dotnet ef migrations has-pending-model-changes` reports none. Never edit a generated migration to fake the order.

    EF writes migration files with a byte order mark and block-scoped namespaces. Mark them as generated code so `dotnet format --verify-no-changes` ignores them. Add this to `.editorconfig`:

    ```ini
    [src/**/Migrations/*.cs]
    generated_code = true
    charset = utf-8-bom
    csharp_style_namespace_declarations = block_scoped:silent
    dotnet_diagnostic.IDE0161.severity = none
    ```

    Apply migrations as a separate step. Do not call `Database.Migrate()` at startup when the environment is Production.

    ```bash
    dotnet ef database update --project src/<Root>.Infrastructure --startup-project src/<Root>.Api
    ```

    For delivery, create an idempotent script with `dotnet ef migrations script --idempotent --output migrations.sql`. Write each migration so the previous application version still works: add before you use, and remove only after no version uses it.

11. Add the development seeder (item 10). Write `IDataSeeder` in `src/<Root>.Application/Common/Abstractions.cs` and `DevelopmentDataSeeder` in `src/<Root>.Infrastructure/Seeding/DevelopmentDataSeeder.cs`. It checks for each row by a natural key before it inserts. Run it from `Program.cs` only when `app.Environment.IsDevelopment()` is true and the setting `Seed:Enabled` is true (default `true`; a test host sets it to `false` and runs the seeder itself). Catch a failure from the seeder and log a warning, so the service still starts when the database is down. Then liveness returns 200 and readiness returns 503 (OBS-04).

    ```csharp
    public static async Task SeedDevelopmentDataAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue("Seed:Enabled", true))
        {
            return;
        }

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSeedSkipped(app.Logger, exception.GetType().Name);
        }
    }
    ```

    The seeded rows need an owner that a real user can have, because the list endpoint shows a user only the rows whose `CreatedBy` equals the user's `sub` claim (SPEC-005 Step 10). Declare one constant, `DevelopmentUsers.SeedOwnerId = "dev-user"`, in `src/<Root>.Application/Common/DevelopmentUsers.cs`. The seeder sets `CreatedBy` to it on every row it inserts. A development token whose `Subject` is `dev-user` then sees the seeded rows. Do not leave the owner as `system` and do not remove the owner filter for seeded rows.

    ```csharp
    var product = Product.Create(sku, name, price);
    product.CreatedBy = DevelopmentUsers.SeedOwnerId;
    await db.Set<Product>().AddAsync(product, cancellationToken);
    ```

    Put the method in `src/<Root>.Api/Seeding/SeedingExtensions.cs`, in a `static partial class` named `SeedingExtensions`. `Program.cs` calls `await app.SeedDevelopmentDataAsync()` before `await app.RunAsync()`. Write `LogSeedSkipped` as a `[LoggerMessage]` method in the same class (warning level, as in SPEC-002 Step 8). Mark the catch with `#pragma warning disable CA1031`.

12. Define the constraint conventions (item 11). Use `IEntityTypeConfiguration<T>`, one class per entity, loaded with `ApplyConfigurationsFromAssembly`. Each configuration sets the key, `IsRequired()`, `HasMaxLength(n)`, `HasIndex(...).IsUnique()` and foreign keys with `HasForeignKey`. Skip this step when `D01` is "MongoDB" or "DynamoDB".

13. Add the conditional parts (item 12).

    1. `SEC04 = "Yes"`: add an `AuditEvents` table that the application can only insert into. Write the audit rows inside `SaveChangesAsync`, in the same transaction as the change.
    2. `I04` is not "No": add `HasQueryFilter(e => e.TenantId == tenantAccessor.TenantId)` for every tenant-owned entity.
    3. `API07.IDEM = "Yes"`: add an `IdempotencyRecords` table with key, request hash, response and expiry. Remove rows after 24 hours. The files are `Idempotency/EfIdempotencyStore.cs`, `Idempotency/IdempotencyRecordEntity.cs` and `Idempotency/IdempotencyRecordConfiguration.cs` in the Infrastructure project. Register `IIdempotencyStore` with `EfIdempotencyStore`. For `SEC04 = "Yes"` the files are in `Audit/` (`file-map.md`).

14. Add the database instrumentation to the OpenTelemetry setup from SPEC-003: `.AddEntityFrameworkCoreInstrumentation()`.

## Pass order and builds

The passes are written in order, but the migration tool needs the finished model (every entity of SPEC-003 to SPEC-005). So create the migrations once, after the last code pass (SPEC-005), in the stages of Step 10.

| When | Checks |
|---|---|
| After SPEC-004 code, per pass | 1 (build and format), 3, 4, 9 |
| After the last code pass (SPEC-005) and the migrations | 2, 5, 6, 7, 8 (they need a database or the full model) |

## Checks

Run these from the repository root. Each must pass.

1. `dotnet build` finishes with 0 warnings and 0 errors, and `dotnet format --verify-no-changes` passes.
2. `docker compose up -d` starts the database, and readiness returns 200. Stop the database: readiness returns 503 and liveness returns 200 (OBS-04).
3. A unit test replaces `IRepository<T>` with a double and runs without a database (DAT-01).
4. Change `Provider` in configuration. No file outside the Infrastructure project changes (DAT-02).
5. An integration test applies all migrations to an empty PostgreSQL container (DAT-03). Name the test method `Migrations_apply_to_an_empty_database`, so its name contains `Migrations`. It asserts that `GetPendingMigrationsAsync()` is empty after the application starts and applies the migrations.

   ```bash
   dotnet test tests/<Root>.IntegrationTests --filter "FullyQualifiedName~Migrations"
   ```

6. A stale update returns 409, and audit fields are filled on insert and update (DAT-04). The sample resource in SPEC-005 exercises this check.
7. A duplicate insert on a unique column returns 409 from the constraint (DAT-05). The sample resource in SPEC-005 exercises this check.
8. Run the seeder twice. The row count does not change (DAT-06).
9. `grep` for `Migrate()` shows no call that runs in Production.

## Done when

All items in the "Done when" list of the language-neutral spec pass.
