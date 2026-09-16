using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealtimeOps.Domain.Common;

namespace RealtimeOps.Infrastructure.Persistence.Configurations;

public static class ConfigurationExtensions
{
    public static void ConfigureConcurrencyVersion<T>(this EntityTypeBuilder<T> builder) where T : class, IConcurrentEntity
    {
        builder.Property(e => e.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }
}
