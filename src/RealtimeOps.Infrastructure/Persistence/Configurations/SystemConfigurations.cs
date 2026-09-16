using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasMaxLength(120).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(120).IsRequired();
        builder.Property(a => a.RequestId).HasMaxLength(64);
        builder.Property(a => a.MetadataJson).HasColumnType("jsonb");
        builder.HasIndex(a => new { a.WorkspaceId, a.CreatedAtUtc });
        builder.HasIndex(a => a.EntityType);
        builder.HasIndex(a => a.ActorUserId);
    }
}

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Type).HasMaxLength(80).IsRequired();
        builder.Property(o => o.PayloadJson).HasColumnType("jsonb");
        builder.Property(o => o.LastError).HasMaxLength(2000);
        builder.HasIndex(o => new { o.Status, o.CreatedAtUtc });
        builder.HasIndex(o => o.LockedUntilUtc);
    }
}
