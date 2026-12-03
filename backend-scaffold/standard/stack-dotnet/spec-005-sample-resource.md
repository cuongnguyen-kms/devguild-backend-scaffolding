# SPEC-005 (C# / ASP.NET Core): Sample Resource

ID: SPEC-005
Implements: `../specs/spec-005-sample-resource.md`
Applies when: `L01 = "C# / .NET"` and `L03 = "ASP.NET Core Web API"`

Read the language-neutral spec first, then `file-map.md` in this folder. This file gives the .NET code and commands for each item. Every path in this file is a path of `file-map.md`. Create only what does not exist, and create no file that the map does not list. If a prerequisite is missing, stop and name the missing pass or choice.

## Variables

| Name | Source | Example |
|---|---|---|
| `<Root>` | `P02` | `Acme.Orders` |
| `<Module>` | first module in `A02`, singular PascalCase (the entity type) | `Product` |
| `<Modules>` | first module in `A02`, plural PascalCase (the folders, as in `architecture.md` Naming rules) | `Products` |
| `<modules>` | `<Modules>` in kebab-case (`API10`) | `products` |

For `A02 = "products"` the entity is `Product`, the folders are `Products`, the table is `products` and the path is `/api/v1/products`.

The examples use `Product` with a unique `Sku` field and a rule that the price is not negative. Replace the fields to fit `<Module>`.

## Files created

The files of this pass are the rows of `file-map.md` with the pass SPEC-005. For the worked example (`Product`, `Products`):

```text
src/<Root>.Domain/<Modules>/<Module>.cs
src/<Root>.Application/<Modules>/<Module>Contracts.cs
src/<Root>.Application/<Modules>/<Module>Validators.cs
src/<Root>.Application/<Modules>/<Module>Mapper.cs
src/<Root>.Application/<Modules>/I<Module>Repository.cs
src/<Root>.Application/<Modules>/I<Module>Service.cs
src/<Root>.Application/<Modules>/<Module>Service.cs
src/<Root>.Infrastructure/<Modules>/<Module>Configuration.cs
src/<Root>.Infrastructure/<Modules>/<Module>Repository.cs
src/<Root>.Api/<Modules>/<Modules>Endpoints.cs
tests/<Root>.UnitTests/<Modules>/<Module>ServiceTests.cs
tests/<Root>.UnitTests/<Modules>/<Module>ValidatorTests.cs
tests/<Root>.IntegrationTests/Support/ApiFactory.cs
tests/<Root>.IntegrationTests/Support/PostgresApiFactory.cs
tests/<Root>.IntegrationTests/Support/Docker.cs
tests/<Root>.IntegrationTests/Support/DockerFactAttribute.cs
tests/<Root>.IntegrationTests/Support/TestClient.cs
tests/<Root>.IntegrationTests/<Modules>/<Module>EndpointTests.cs
```

The migration for the table is created in SPEC-004 Step 10 (`Migrations/<timestamp>_Add<Module>.cs` and its designer file).

## Steps

1. Write the entity in `src/<Root>.Domain/<Modules>/<Module>.cs`. It inherits `BaseEntity`. It has a private setter on every field, a factory method and one method per business rule. (Item 1)

   ```csharp
   public sealed class Product : BaseEntity
   {
       private Product() { }

       public string Sku { get; private set; } = default!;
       public string Name { get; private set; } = default!;
       public decimal Price { get; private set; }

       public static Product Create(string sku, string name, decimal price)
       {
           var product = new Product { Sku = sku, Name = name };
           product.ChangePrice(price);
           return product;
       }

       public void Rename(string name) => Name = name;

       public void ChangePrice(decimal price)
       {
           if (price < 0) throw new DomainException("Price must not be negative.");
           Price = price;
       }
   }
   ```

   The error handler from SPEC-003 Step 3 already maps `DomainException` to 400. Add no second mapping.

2. Add the repository interface and its implementation (item 2).

   ```csharp
   // src/<Root>.Application/<Modules>/I<Module>Repository.cs
   public interface IProductRepository : IRepository<Product> { }

   // src/<Root>.Infrastructure/<Modules>/<Module>Repository.cs
   internal sealed class ProductRepository(AppDbContext db) : EfRepository<Product>(db), IProductRepository { }
   ```

   Register it in `AddInfrastructure`: `services.AddScoped<IProductRepository, ProductRepository>()`. Add the search operation of Step 9 to the interface and the class: `Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken)`. The base `ListAsync` takes no owner and no filter, so the List endpoint does not call it.

3. Add the entity configuration and the migration (item 3). Write the configuration in `src/<Root>.Infrastructure/<Modules>/<Module>Configuration.cs`. Set the table name, key, `IsRequired`, `HasMaxLength` and a unique index on the unique field.

   ```csharp
   public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
   {
       public void Configure(EntityTypeBuilder<Product> b)
       {
           b.ToTable("products");
           b.HasKey(p => p.Id);
           b.Property(p => p.Sku).HasColumnName("sku").IsRequired().HasMaxLength(50);
           b.Property(p => p.Name).HasColumnName("name").IsRequired().HasMaxLength(200);
           b.Property(p => p.Price).HasColumnName("price").HasPrecision(18, 2);
           b.Property(p => p.Version).IsRowVersion();
           b.HasIndex(p => p.Sku).IsUnique();
       }
   }
   ```

   Every column name is snake_case: `id`, `sku`, `name`, `price`, `created_at`, `created_by`, `updated_at`, `updated_by`. `BaseEntityMapping` (`src/<Root>.Infrastructure/Persistence/BaseEntityMapping.cs`) sets the names of the base columns in the same way (`HasColumnName("created_at")` and so on), and each entity configuration calls it. The version column is the system column `xmin`. Name the table in plural snake_case (`products`).

   Create the migration with the command of SPEC-004 Step 10 (connection string in the same command). It is the last of the three migrations, so run it with the full model and no `MIGRATION_STAGE`. This is the only command of this step. In bash:

   ```bash
   Database__ConnectionString="Host=localhost;Database=design;Username=app;Password=design" dotnet ef migrations add Add<Module> --project src/<Root>.Infrastructure --startup-project src/<Root>.Api --output-dir Migrations
   ```

   In Windows PowerShell, set the variable on the same line, then remove it:

   ```powershell
   $env:Database__ConnectionString = "Host=localhost;Database=design;Username=app;Password=design"; dotnet ef migrations add Add<Module> --project src/<Root>.Infrastructure --startup-project src/<Root>.Api --output-dir Migrations; Remove-Item Env:Database__ConnectionString
   ```

   The migration lists the version column as a column named `xmin` (type `xid`, `rowVersion: true`) in the generated C#. This is correct: PostgreSQL has this system column in every table, and Npgsql does not create it. Keep the generated code unchanged.

   Add the sample rows to the seeder, each guarded by its unique field. Set `CreatedBy` of each seeded row to `DevelopmentUsers.SeedOwnerId` (SPEC-004 Step 11), so that the development token with `Subject` `dev-user` lists them.

4. Write the request types, response types and commands in `src/<Root>.Application/<Modules>/<Module>Contracts.cs` (item 4). Use records. Map with the mapper from SPEC-003. (Item 4)

   ```csharp
   public sealed record CreateProductRequest(string Sku, string Name, decimal Price);
   public sealed record UpdateProductRequest(string Name, decimal Price);
   public sealed record ProductResponse(Guid Id, string Sku, string Name, decimal Price, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, uint Version);
   ```

   `Version` is the row version from `BaseEntity`. The endpoints send it as the `ETag` header (Step 8). The response never holds `CreatedBy` or `UpdatedBy`. Map with Mapperly. It reports an unmapped source property as an error (RMG020), so ignore the two audit owner properties by name:

   ```csharp
   [Mapper]
   public static partial class ProductMapper
   {
       [MapperIgnoreSource(nameof(Product.CreatedBy))]
       [MapperIgnoreSource(nameof(Product.UpdatedBy))]
       public static partial ProductResponse ToResponse(Product entity);
   }
   ```

   Add the list request `ListProductsRequest(int Page, int PageSize, string? Sort, string? Sku)` and the list response `PagedResult<ProductResponse>` to the same file, with the static class `ProductSortFields` (the allow-list of Step 9). The mapper `ProductMapper` is in `<Module>Mapper.cs`. Add commands only when the application service needs them.

5. Write a validator for each request type, all in `src/<Root>.Application/<Modules>/<Module>Validators.cs` (item 5).

   ```csharp
   public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
   {
       public CreateProductRequestValidator()
       {
           RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
           RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
           RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
       }
   }
   ```

6. Write the application service (item 6) in `src/<Root>.Application/<Modules>/<Module>Service.cs`, with its interface in `I<Module>Service.cs`. It takes the repository, the unit of work and `ICurrentUser` (SPEC-004 Step 5). The mapper is a static class. Each method takes a `CancellationToken`. Throw `NotFoundException` when the entity is missing or belongs to another user (Step 10).

   ```csharp
   public sealed class ProductService(IProductRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser) : IProductService
   {
       public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken ct)
       {
           var entity = Product.Create(request.Sku, request.Name, request.Price);
           await repository.AddAsync(entity, ct);
           await unitOfWork.SaveChangesAsync(ct);
           return ProductMapper.ToResponse(entity);
       }
   }
   ```

   Add `GetAsync`, `ListAsync`, `UpdateAsync` and `DeleteAsync` in the same form. `UpdateAsync` takes the expected version (`uint?`, read from `If-Match`) and throws `PreconditionFailedException` (SPEC-003 Step 3) when it is set and differs from the entity version. Register `IProductService` in `AddApplication`.

7. Map the endpoints in `src/<Root>.Api/<Modules>/<Modules>Endpoints.cs` (item 7). Use a versioned route group with a plural kebab-case name from `API10`. IDs go in the path and filters in the query string. (Items 7, 8)

   ```csharp
   public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
   {
       var group = app.NewVersionedApi("<Modules>")
           .MapGroup("/api/v{version:apiVersion}/<modules>")
           .HasApiVersion(1.0)
           .RequireAuthorization();

       group.MapGet("/", ListAsync).RequireAuthorization(Permissions.ProductsRead);
       group.MapGet("/{id:guid}", GetAsync).RequireAuthorization(Permissions.ProductsRead);
       group.MapPost("/", CreateAsync).RequireAuthorization(Permissions.ProductsWrite).AddEndpointFilter<ValidationFilter<CreateProductRequest>>();
       group.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization(Permissions.ProductsWrite).AddEndpointFilter<ValidationFilter<UpdateProductRequest>>();
       group.MapDelete("/{id:guid}", DeleteAsync).RequireAuthorization(Permissions.ProductsDelete);
       return app;
   }
   ```

   Call `MapProducts()` from `MapApi`.

8. Return these status codes (item 8).

   | Operation | Success | Errors |
   |---|---|---|
   | List | 200 | 400 |
   | Get by ID | 200 | 404 |
   | Create | 201 with `Location` | 400, 409 |
   | Update | 200 with the updated resource | 400, 404, 409, 412 |
   | Delete | 204 | 404 |

   Build the 201 result with `Results.CreatedAtRoute` or `Results.Created($"/api/v1/<modules>/{id}", body)`. Send the row version as `ETag` (`"<Version>"`, in quotes) on every 200 and 201 response for a `<Module>`. Read `If-Match` on update, strip the quotes, and pass the number to the service. Return 412 when it does not match the row version. When `If-Match` is absent, the update proceeds and the concurrency token still gives 409 on a stale save. Never return 200 with an error body. Add the `Allow` header to a 405 response in the status code handler.

9. Implement List (item 9). The List operation of the service calls `SearchAsync` of the sample repository (Step 2). `SearchAsync` takes the owner (`currentUser.Id`), the `Sku` filter and the `sort` value. It keeps only rows whose `CreatedBy` equals the owner, filters by `Sku` when it is given, sorts by the allow-listed field, orders by ID after it, and returns one page and the total count. Apply the filter and sort allow-lists. Order by the requested field, then by ID. The `sort` query parameter holds one allow-listed field name. A leading minus sign (`-price`) means descending order, and no sign means ascending (see `API-09` in `../../checklist/02-api.md`). Reject an unknown field and a page size above 100 with 400.

   ```csharp
   private static readonly Dictionary<string, Expression<Func<Product, object>>> SortFields = new(StringComparer.OrdinalIgnoreCase)
   {
       ["sku"] = p => p.Sku,
       ["name"] = p => p.Name,
       ["price"] = p => p.Price,
   };
   ```

   Return `meta` with `page`, `pageSize` and `totalCount`.

10. Add the permissions (item 10). The `Permissions` class, its three constants, the `All` list and the three policies already exist (SPEC-003 Step 13); do not edit them again. Check ownership or the tenant in the application service. The seeded rows have the owner `dev-user` (SPEC-004 Step 11), so a development token for that subject sees them in the list. The owner of a row is its `CreatedBy` value (set from `ICurrentUser.Id` in SPEC-004 Step 5). The service compares `CreatedBy` with `currentUser.Id` for Get, Update and Delete, and the repository filters List by `CreatedBy`. Return 404 for another user's resource. With `I04` not "No", check the tenant in the same way.

11. Write unit tests for the application service in `tests/<Root>.UnitTests/<Modules>/<Module>ServiceTests.cs`, and for the validators in `<Module>ValidatorTests.cs` (item 11). Use xUnit and NSubstitute. Cover success for each operation and each business rule.

    ```csharp
    [Fact]
    public async Task CreateAsync_returns_response_when_request_is_valid()
    {
        var repository = Substitute.For<IProductRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns("user-1");
        var service = new ProductService(repository, unitOfWork, currentUser);

        var result = await service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", 2m), CancellationToken.None);

        Assert.Equal("SKU-1", result.Sku);
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
    ```

12. Write integration tests in `tests/<Root>.IntegrationTests/<Modules>/<Module>EndpointTests.cs` (item 12). The support types are in `Support/` (one type per file): `ApiFactory`, `PostgresApiFactory`, `Docker`, `DockerFactAttribute` and `TestClient`. Start the application with `WebApplicationFactory<Program>`. Use a PostgreSQL container from Testcontainers and a test token. (Item 12) Give the fixture one public constructor only (xUnit fails on a fixture with several). Use the current builder form `new PostgreSqlBuilder("postgres:17")`: the parameterless `new PostgreSqlBuilder()` is obsolete in Testcontainers 4.17 and fails the strict build. Set `Seed:Enabled` to `false` in the factory.

    ```csharp
    public class ApiFactory : WebApplicationFactory<Program>
    {
        public virtual string ConnectionString =>
            "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2;Command Timeout=2";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Database:ConnectionString", ConnectionString);
            builder.UseSetting("Seed:Enabled", "false");
        }
    }

    public sealed class PostgresApiFactory : ApiFactory, IAsyncLifetime
    {
        private readonly PostgreSqlContainer? _db = Docker.IsAvailable ? new PostgreSqlBuilder("postgres:17").Build() : null;

        public override string ConnectionString => _db?.GetConnectionString() ?? base.ConnectionString;

        public async Task InitializeAsync()
        {
            if (_db is null) return;
            await _db.StartAsync();
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        public new async Task DisposeAsync()
        {
            if (_db is not null) await _db.DisposeAsync();
        }
    }
    ```

    When Docker is not available, skip the tests that need the container. Never fail them and never fake them. Add a `DockerFactAttribute` that sets `Skip` to a reason when `docker info` does not succeed, and use it instead of `[Fact]` on those tests. Record the skipped tests as Not done with this reason in the compliance report (`AGENTS.md` step 2.5).

    ```csharp
    public sealed class DockerFactAttribute : FactAttribute
    {
        public DockerFactAttribute()
        {
            if (!Docker.IsAvailable)
            {
                Skip = "Docker is not available: this test needs a PostgreSQL container (Testcontainers).";
            }
        }
    }
    ```

    `Docker.IsAvailable` is a static property of the static class `Docker` (`Support/Docker.cs`). It runs `docker info` once and returns true when the exit code is 0 within 10 seconds. Write it like this:

    ```csharp
    internal static class Docker
    {
        private static readonly Lazy<bool> Available = new(Probe);

        public static bool IsAvailable => Available.Value;

        private static bool Probe()
        {
            try
            {
                var info = new ProcessStartInfo("docker", "info")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                using var process = Process.Start(info);
                if (process is null) return false;
                if (!process.WaitForExit(TimeSpan.FromSeconds(10)))
                {
                    process.Kill();
                    return false;
                }
                return process.ExitCode == 0;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
    ```

    `TestClient` (`Support/TestClient.cs`) gets a token from the development token endpoint (SPEC-003 Step 12) and returns an `HttpClient` with the `Authorization` header set. Test names use underscores (`.editorconfig` exempts test code from CA1707, SPEC-001 Step 7). Name the migration test `Migrations_apply_to_an_empty_database` (SPEC-004 Check 5). Test class files for the other checks are in `file-map.md`.

    Split the tests by what they need. A test that touches no table (the pipeline, the error format, authentication, validation, the OpenAPI document, the health and token endpoints) uses a base factory, `ApiFactory`, with a placeholder connection string such as `Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2`, and `Seed:Enabled` set to `false`. It needs no Docker and always runs. A test that reads or writes a table (the five operations, 409, the migrations test, the idempotency test) uses a second factory, `PostgresApiFactory`, that derives from `ApiFactory`, starts the PostgreSQL container, applies the migrations once and replaces the connection string. Mark each of these tests with `DockerFact`, so that it is skipped when Docker is missing. The factory starts a container only when Docker is available.

    Cover all five operations with status code and `Location` header. Cover 400, 401, 403, 404 and 409 (duplicate unique field and stale update). Cover a page size above 100 and an unknown sort field. Assert that the audit fields are set after insert and update.

13. Add the README section "Reference pattern" (item 13, a row of the table in SPEC-002 Step 9). Name the sample as the reference pattern. List the steps to add the next feature: entity, configuration, migration, repository, requests and validators, service, endpoints, permissions, tests. State that the OpenAPI document shows the body without the envelope (SPEC-003 Step 4).

14. Add the conditional parts (item 14). With `API07.IDEM = "Yes"` the create endpoint carries `.WithMetadata(new IdempotentMetadata())` (SPEC-003 Step 4), and the idempotency filter is on the module group: `group.AddEndpointFilter<IdempotencyFilter>()` first, then `group.AddEndpointFilter<SuccessEnvelopeFilter>()` (SPEC-003 Step 22). Do not add the filter to the single endpoint. With contract-first `API09`, add the entry to `openapi.yaml`.

## Checks

Run these from the repository root. Each must pass.

1. `dotnet test` runs the unit and integration tests green (API-01, API-15).
2. An invalid create request returns 400 with an error entry for the failing field (API-04).
3. The OpenAPI document holds no `Product` entity schema, only request and response types (API-08).
4. The OpenAPI paths hold plural kebab-case nouns and no verbs (API-14).
5. A test sends page size 101 and an unknown sort field. Both return 400 (API-09).
6. The sample operations call `IRepository<T>` through the repository (DAT-01). Switching `Provider` changes nothing outside Infrastructure (DAT-02).
7. `dotnet ef database update` applies to an empty database (DAT-03).
8. A stale update returns 409, and the audit fields are filled (DAT-04). A duplicate `Sku` returns 409 (DAT-05).
9. Run the seeder twice. The sample rows stay unchanged (DAT-06).
10. Re-check API-02, API-03, API-05, API-06 and API-07 on the sample endpoints.
11. `dotnet build` finishes with 0 warnings and `dotnet format --verify-no-changes` passes.

## Done when

All items in the "Done when" list of the language-neutral spec pass.
