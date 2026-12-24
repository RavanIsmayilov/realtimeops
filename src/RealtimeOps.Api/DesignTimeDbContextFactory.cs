using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Api;

/// <summary>Lets the migration tools run without the settings and background workers of the API.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__Postgres"))
            .UseSnakeCaseNamingConvention()
            .Options);
}
