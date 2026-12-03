using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class IdempotencyRecord
{
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";

    public string Key { get; set; } = default!;

    public string RequestHash { get; set; } = default!;

    public string State { get; set; } = InProgress;

    public int? ResponseStatus { get; set; }

    public string? ResponseLocation { get; set; }

    public string? ResponseBody { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasColumnName("key").HasMaxLength(200);
        builder.Property(r => r.RequestHash).HasColumnName("request_hash").IsRequired().HasMaxLength(64);
        builder.Property(r => r.State).HasColumnName("state").IsRequired().HasMaxLength(20);
        builder.Property(r => r.ResponseStatus).HasColumnName("response_status");
        builder.Property(r => r.ResponseLocation).HasColumnName("response_location").HasMaxLength(500);
        builder.Property(r => r.ResponseBody).HasColumnName("response_body");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.ExpiresAt).HasColumnName("expires_at");
        builder.HasIndex(r => r.ExpiresAt);
    }
}
