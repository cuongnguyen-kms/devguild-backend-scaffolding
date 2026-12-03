using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class IdempotencyRecordEntity
{
    public required string Key { get; init; }

    public required string RequestHash { get; init; }

    public bool Completed { get; set; }

    public int StatusCode { get; set; }

    public string? ContentType { get; set; }

    public string? Location { get; set; }

    public string? ETag { get; set; }

    public string? Body { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecordEntity>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecordEntity> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasColumnName("key").IsRequired().HasMaxLength(450);
        builder.Property(r => r.RequestHash).HasColumnName("request_hash").IsRequired().HasMaxLength(64);
        builder.Property(r => r.Completed).HasColumnName("completed").IsRequired();
        builder.Property(r => r.StatusCode).HasColumnName("status_code").IsRequired();
        builder.Property(r => r.ContentType).HasColumnName("content_type").HasMaxLength(200);
        builder.Property(r => r.Location).HasColumnName("location").HasMaxLength(500);
        builder.Property(r => r.ETag).HasColumnName("etag").HasMaxLength(100);
        builder.Property(r => r.Body).HasColumnName("body");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.HasIndex(r => r.ExpiresAt);
    }
}
