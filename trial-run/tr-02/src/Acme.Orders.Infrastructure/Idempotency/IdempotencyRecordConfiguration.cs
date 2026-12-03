using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasColumnName("key").IsRequired().HasMaxLength(300);
        builder.Property(r => r.RequestHash).HasColumnName("request_hash").IsRequired().HasMaxLength(64);
        builder.Property(r => r.State).HasColumnName("state").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(r => r.StatusCode).HasColumnName("status_code");
        builder.Property(r => r.HeadersJson).HasColumnName("headers_json");
        builder.Property(r => r.Body).HasColumnName("body");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.HasIndex(r => r.ExpiresAt);
    }
}
