# Area 4: Data and Persistence

This file holds checklist items DAT-01 to DAT-06. Some items always apply and some depend on choices. See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `DAT-01` Has a persistence library with base operations

- Level: MUST
- Trigger: Always
- Requirement: A shared data-access base offers get by ID, paged list, add, update, delete and exists, plus a unit of work for saving. All methods accept a cancellation token. Feature-specific queries live in feature repositories.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  public interface IRepository<T> where T : Entity {
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PagedResult<T>> ListAsync(PageRequest page, CancellationToken ct);
    void Add(T entity); void Update(T entity); void Remove(T entity);
  }
  public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken ct); }
  ```

- How to verify: The sample CRUD uses the base operations. Unit tests replace the repository with a test double.

### `DAT-02` Has provider-neutral database configuration

- Level: SHOULD
- Trigger: `D01 = "Provider-neutral (PostgreSQL by default)"`
- Requirement: Configuration chooses the database provider (D01). Provider-specific code is isolated in the infrastructure layer.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  "Database": { "Provider": "PostgreSQL", "ConnectionString": "" }
  Provider switch -> UseNpgsql(...) / UseSqlServer(...)
  ```

- How to verify: Changing the provider in configuration needs no code change outside the infrastructure layer.

### `DAT-03` Has database migrations

- Level: MUST
- Trigger: Always
- Requirement: Migrations (D03) are kept in source control. A separate step applies them. They are never applied automatically at startup in Production. They are backward compatible.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  dotnet ef migrations add InitialCreate -o Persistence/Migrations
  dotnet ef migrations bundle -> run in deploy pipeline before rollout
  ```

- How to verify: Integration tests apply all migrations to an empty database.

### `DAT-04` Has entity base conventions

- Level: MUST
- Trigger: Always
- Requirement: A base entity holds the D04 ID, the D06 audit columns (filled automatically), the D05 delete strategy and the D07 concurrency token.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  public abstract class Entity {
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public uint RowVersion { get; set; } // concurrency
  }
  ```

- How to verify: A stale update returns 409. Audit fields are filled on insert and update.

### `DAT-05` Has database constraints

- Level: MUST
- Trigger: `D01` is not "MongoDB" and not "DynamoDB"
- Requirement: Primary keys, foreign keys, unique indexes, NOT NULL and maximum lengths are defined in the mappings and are present in the migrations.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
  builder.HasIndex(p => p.Sku).IsUnique();
  ```

- How to verify: Inserting a duplicate SKU returns 409 from the database constraint.

### `DAT-06` Has development seed data

- Level: SHOULD
- Trigger: Always
- Requirement: An idempotent seeder runs only in Development and in tests.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  if (app.Environment.IsDevelopment()) await DevDataSeeder.SeedAsync(db);
  ```

- How to verify: Running the seeder twice changes nothing.
