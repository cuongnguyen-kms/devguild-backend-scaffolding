using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecordEntity>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecordEntity> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasColumnName("key").IsRequired().HasMaxLength(400);
        builder.Property(r => r.RequestHash).HasColumnName("request_hash").IsRequired().HasMaxLength(64);
        builder.Property(r => r.Completed).HasColumnName("completed");
        builder.Property(r => r.StatusCode).HasColumnName("status_code");
        builder.Property(r => r.ContentType).HasColumnName("content_type").HasMaxLength(200);
        builder.Property(r => r.Location).HasColumnName("location").HasMaxLength(2000);
        builder.Property(r => r.ETag).HasColumnName("etag").HasMaxLength(200);
        builder.Property(r => r.Body).HasColumnName("body");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.ExpiresAt).HasColumnName("expires_at");
        builder.HasIndex(r => r.ExpiresAt);
    }
}
