using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaasBillingPlatform.Core.Features.Notifications.Entities;

namespace SaasBillingPlatform.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.HasKey(o => o.Id);

        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.IdempotencyKey).IsUnique();
        builder.HasIndex(o => o.NextRetryAt);

        builder.Property(o => o.Type).IsRequired().HasMaxLength(20);
        builder.Property(o => o.Payload).HasColumnType("nvarchar(max)");
        builder.Property(o => o.IdempotencyKey).IsRequired().HasMaxLength(256);
        builder.Property(o => o.Status).HasConversion<string>();

        // No soft delete on outbox — we hard delete after processing
     
    }
}