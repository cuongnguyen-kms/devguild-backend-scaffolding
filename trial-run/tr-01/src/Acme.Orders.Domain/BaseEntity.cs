namespace Acme.Orders.Domain;

/// <summary>
/// Base for every persisted entity: UUID v7 id (D04), audit columns (D06), hard delete (D05),
/// optimistic concurrency token (D07). Plain properties only, no framework types.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    /// <summary>Row version. Filled by the database.</summary>
    public uint Version { get; set; }
}
