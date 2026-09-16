using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Escalations;
using RealtimeOps.Infrastructure.Audit;
using RealtimeOps.Infrastructure.Escalations;
using RealtimeOps.Infrastructure.Identity;
using RealtimeOps.Infrastructure.Notifications;
using RealtimeOps.Infrastructure.Outbox;
using RealtimeOps.Infrastructure.Persistence;
using RealtimeOps.Infrastructure.Persistence.Repositories;
using RealtimeOps.Infrastructure.Presence;
using RealtimeOps.Infrastructure.Security;

namespace RealtimeOps.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres"))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager<SignInManager<ApplicationUser>>()
            .AddDefaultTokenProviders();

        services.AddDataProtection();

        services.Configure<Outbox.OutboxOptions>(configuration.GetSection("Outbox"));
        services.Configure<EscalationOptions>(configuration.GetSection("Escalation"));
        services.Configure<PresenceOptions>(configuration.GetSection("Presence"));
        services.Configure<WebhookOptions>(configuration.GetSection("Webhook"));
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.Configure<NotificationDeliveryOptions>(configuration.GetSection("NotificationDelivery"));

        services.AddScoped<IIncidentNumberGenerator, IncidentNumberGenerator>();
        services.AddScoped<IIncidentEventSequencer, IncidentEventSequencer>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<ISecretProtector, SecretProtector>();
        services.AddScoped<IWebhookUrlValidator, WebhookUrlValidator>();
        services.AddScoped<IWebhookSender, WebhookSender>();
        services.AddScoped<IEmailSender, DevFileEmailSender>();
        services.AddScoped<IEscalationOccurrenceClaimer, EscalationOccurrenceClaimer>();

        services.AddSingleton<InMemoryPresenceTracker>();
        services.AddSingleton<IPresenceTracker>(sp => sp.GetRequiredService<InMemoryPresenceTracker>());

        services.AddHttpClient();

        services.AddHostedService<OutboxProcessorBackgroundService>();
        services.AddHostedService<EscalationBackgroundService>();
        services.AddHostedService<NotificationDeliveryProcessor>();
        services.AddHostedService<PresenceExpiryBackgroundService>();

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("postgres");

        return services;
    }
}
