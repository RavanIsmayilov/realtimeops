using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class NotificationChannelConfiguration : IEntityTypeConfiguration<NotificationChannel>
{
    public void Configure(EntityTypeBuilder<NotificationChannel> builder)
    {
        builder.ToTable("notification_channels");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.WebhookUrl).HasMaxLength(500);
        builder.Property(c => c.EncryptedSecret).HasMaxLength(4000);
        builder.HasIndex(c => c.WorkspaceId);
        builder.ConfigureConcurrencyVersion();
    }
}

public class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.ToTable("notification_deliveries");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.PayloadJson).HasColumnType("jsonb");
        builder.Property(d => d.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.Property(d => d.LastError).HasMaxLength(2000);
        builder.HasIndex(d => d.IdempotencyKey).IsUnique();
        builder.HasIndex(d => new { d.Status, d.NextAttemptAtUtc });
        builder.HasIndex(d => d.RecipientUserId);
        builder.HasIndex(d => d.IncidentId);
    }
}
