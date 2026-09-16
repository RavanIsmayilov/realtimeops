using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class IncidentTaskConfiguration : IEntityTypeConfiguration<IncidentTask>
{
    public void Configure(EntityTypeBuilder<IncidentTask> builder)
    {
        builder.ToTable("incident_tasks");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(2000);
        builder.Property(t => t.BlockedReason).HasMaxLength(1000);
        builder.Property(t => t.CancellationReason).HasMaxLength(1000);
        builder.HasIndex(t => new { t.IncidentId, t.Status });
        builder.HasIndex(t => t.AssigneeUserId);
        builder.HasIndex(t => t.DueAtUtc);
        builder.ConfigureConcurrencyVersion();
    }
}

public class IncidentMessageConfiguration : IEntityTypeConfiguration<IncidentMessage>
{
    public void Configure(EntityTypeBuilder<IncidentMessage> builder)
    {
        builder.ToTable("incident_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Body).HasMaxLength(IncidentMessage.MaxBodyLength).IsRequired();
        builder.HasIndex(m => new { m.IncidentId, m.EventSequence }).IsUnique();
    }
}

public class TimelineEventConfiguration : IEntityTypeConfiguration<TimelineEvent>
{
    public void Configure(EntityTypeBuilder<TimelineEvent> builder)
    {
        builder.ToTable("timeline_events");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Summary).HasMaxLength(1000).IsRequired();
        builder.Property(t => t.MetadataJson).HasColumnType("jsonb");
        builder.HasIndex(t => new { t.IncidentId, t.Sequence }).IsUnique();
        builder.HasIndex(t => new { t.WorkspaceId, t.OccurredAtUtc });
    }
}

public class IncidentSubscriberConfiguration : IEntityTypeConfiguration<IncidentSubscriber>
{
    public void Configure(EntityTypeBuilder<IncidentSubscriber> builder)
    {
        builder.ToTable("incident_subscribers");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => new { s.IncidentId, s.UserId }).IsUnique();
    }
}
