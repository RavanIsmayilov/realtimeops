using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class EscalationPolicyConfiguration : IEntityTypeConfiguration<EscalationPolicy>
{
    public void Configure(EntityTypeBuilder<EscalationPolicy> builder)
    {
        builder.ToTable("escalation_policies");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(2000);
        builder.HasIndex(p => p.WorkspaceId);
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(p => p.Levels).WithOne().HasForeignKey(l => l.EscalationPolicyId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Levels).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class EscalationLevelConfiguration : IEntityTypeConfiguration<EscalationLevel>
{
    public void Configure(EntityTypeBuilder<EscalationLevel> builder)
    {
        builder.ToTable("escalation_levels");
        builder.HasKey(l => l.Id);
        builder.HasIndex(l => new { l.EscalationPolicyId, l.Order });

        builder.Property<List<WorkspaceRole>>("_roles").HasColumnName("target_roles");
        builder.Property<List<Guid>>("_notificationChannelIds").HasColumnName("notification_channel_ids");
        builder.Ignore(l => l.TargetRoles);
        builder.Ignore(l => l.NotificationChannelIds);
    }
}

public class EscalationOccurrenceConfiguration : IEntityTypeConfiguration<EscalationOccurrence>
{
    public void Configure(EntityTypeBuilder<EscalationOccurrence> builder)
    {
        builder.ToTable("escalation_occurrences");
        builder.HasKey(o => o.Id);
        builder.HasIndex(o => new { o.Status, o.DueAtUtc });
        builder.HasIndex(o => o.IncidentId);
        builder.HasIndex(o => new { o.IncidentId, o.EscalationLevelId, o.RepeatIndex }).IsUnique();
    }
}
