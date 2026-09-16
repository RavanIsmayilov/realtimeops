using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("teams");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(120).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(1000);
        builder.HasIndex(t => t.WorkspaceId);
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(t => t.Members).WithOne().HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("team_members");
        builder.HasKey(m => m.Id);
        builder.HasIndex(m => new { m.TeamId, m.UserId }).IsUnique();
    }
}

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).HasMaxLength(120).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(1000);
        builder.Property(s => s.RepositoryUrl).HasMaxLength(500);
        builder.Property(s => s.DocumentationUrl).HasMaxLength(500);
        builder.Property(s => s.RunbookUrl).HasMaxLength(500);
        builder.HasIndex(s => s.WorkspaceId);
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(s => s.Dependencies).WithOne().HasForeignKey(d => d.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Dependencies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ServiceDependencyConfiguration : IEntityTypeConfiguration<ServiceDependency>
{
    public void Configure(EntityTypeBuilder<ServiceDependency> builder)
    {
        builder.ToTable("service_dependencies");
        builder.HasKey(d => d.Id);
        builder.HasIndex(d => new { d.ServiceId, d.DependsOnServiceId }).IsUnique();
    }
}
