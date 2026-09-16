using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class RunbookConfiguration : IEntityTypeConfiguration<Runbook>
{
    public void Configure(EntityTypeBuilder<Runbook> builder)
    {
        builder.ToTable("runbooks");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(2000);
        builder.HasIndex(r => r.WorkspaceId);
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(r => r.Steps).WithOne().HasForeignKey(s => s.RunbookId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class RunbookStepConfiguration : IEntityTypeConfiguration<RunbookStep>
{
    public void Configure(EntityTypeBuilder<RunbookStep> builder)
    {
        builder.ToTable("runbook_steps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Instructions).HasMaxLength(4000).IsRequired();
        builder.Property(s => s.DefaultOwnerRole).HasMaxLength(60);
        builder.HasIndex(s => new { s.RunbookId, s.SortOrder });
    }
}

public class IncidentRunbookConfiguration : IEntityTypeConfiguration<IncidentRunbook>
{
    public void Configure(EntityTypeBuilder<IncidentRunbook> builder)
    {
        builder.ToTable("incident_runbooks");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(2000);
        builder.HasIndex(r => r.IncidentId);
        builder.Ignore(r => r.ProgressPercentage);

        builder.HasMany(r => r.Steps).WithOne().HasForeignKey(s => s.IncidentRunbookId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class IncidentRunbookStepConfiguration : IEntityTypeConfiguration<IncidentRunbookStep>
{
    public void Configure(EntityTypeBuilder<IncidentRunbookStep> builder)
    {
        builder.ToTable("incident_runbook_steps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Instructions).HasMaxLength(4000).IsRequired();
        builder.Property(s => s.DefaultOwnerRole).HasMaxLength(60);
        builder.Property(s => s.SkipReason).HasMaxLength(1000);
        builder.HasIndex(s => new { s.IncidentRunbookId, s.SortOrder });
    }
}
