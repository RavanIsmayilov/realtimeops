using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("incidents");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.IncidentNumber).HasMaxLength(32).IsRequired();
        builder.Property(i => i.Title).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(4000).IsRequired();
        builder.Property(i => i.DetectionSource).HasMaxLength(200);
        builder.Property(i => i.CustomerImpactSummary).HasMaxLength(4000);
        builder.Property(i => i.InternalSummary).HasMaxLength(4000);
        builder.Property(i => i.ResolutionSummary).HasMaxLength(4000);
        builder.Property(i => i.FinalSummary).HasMaxLength(4000);
        builder.Property(i => i.CancellationReason).HasMaxLength(1000);

        builder.HasIndex(i => new { i.WorkspaceId, i.IncidentNumber }).IsUnique();
        builder.HasIndex(i => new { i.WorkspaceId, i.Status });
        builder.HasIndex(i => new { i.WorkspaceId, i.StartedAtUtc });
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(i => i.AffectedServices).WithOne().HasForeignKey(a => a.IncidentId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.AffectedServices).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(i => i.Responders).WithOne().HasForeignKey(r => r.IncidentId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Responders).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class IncidentAffectedServiceConfiguration : IEntityTypeConfiguration<IncidentAffectedService>
{
    public void Configure(EntityTypeBuilder<IncidentAffectedService> builder)
    {
        builder.ToTable("incident_affected_services");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.IncidentId, a.ServiceId }).IsUnique();
    }
}

public class IncidentResponderConfiguration : IEntityTypeConfiguration<IncidentResponder>
{
    public void Configure(EntityTypeBuilder<IncidentResponder> builder)
    {
        builder.ToTable("incident_responders");
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new { r.IncidentId, r.UserId }).IsUnique();
    }
}

public class IncidentNumberCounterConfiguration : IEntityTypeConfiguration<IncidentNumberCounter>
{
    public void Configure(EntityTypeBuilder<IncidentNumberCounter> builder)
    {
        builder.ToTable("incident_number_counters");
        builder.HasKey(c => c.Id);
        builder.HasIndex(c => new { c.WorkspaceId, c.Year }).IsUnique();
    }
}
