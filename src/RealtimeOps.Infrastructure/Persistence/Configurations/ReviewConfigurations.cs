using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public class PostIncidentReviewConfiguration : IEntityTypeConfiguration<PostIncidentReview>
{
    public void Configure(EntityTypeBuilder<PostIncidentReview> builder)
    {
        builder.ToTable("post_incident_reviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.ExecutiveSummary).HasMaxLength(4000);
        builder.Property(r => r.CustomerImpact).HasMaxLength(4000);
        builder.Property(r => r.DetectionAnalysis).HasMaxLength(4000);
        builder.Property(r => r.ResponseAnalysis).HasMaxLength(4000);
        builder.Property(r => r.RootCauseDescription).HasMaxLength(4000);
        builder.Property(r => r.WhatWentWell).HasMaxLength(4000);
        builder.Property(r => r.WhatWentPoorly).HasMaxLength(4000);
        builder.HasIndex(r => r.IncidentId).IsUnique();
        builder.ConfigureConcurrencyVersion();

        builder.HasMany(r => r.CorrectiveActions).WithOne().HasForeignKey(a => a.PostIncidentReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.CorrectiveActions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class CorrectiveActionConfiguration : IEntityTypeConfiguration<CorrectiveAction>
{
    public void Configure(EntityTypeBuilder<CorrectiveAction> builder)
    {
        builder.ToTable("corrective_actions");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Description).HasMaxLength(1000).IsRequired();
        builder.HasIndex(a => a.PostIncidentReviewId);
    }
}
