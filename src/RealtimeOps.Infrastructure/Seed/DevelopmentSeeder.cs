using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Infrastructure.Identity;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Seed;

public class DevelopmentSeeder
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DevelopmentSeeder(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await _db.Workspaces.AnyAsync(cancellationToken))
        {
            Console.WriteLine("Seed data already present. Skipping.");
            return;
        }

        var owner = await CreateUserAsync("avery.chen@example.com", "Avery Chen", "DevPassword!1", cancellationToken);
        var commander = await CreateUserAsync("jordan.reyes@example.com", "Jordan Reyes", "DevPassword!2", cancellationToken);
        var responder1 = await CreateUserAsync("sam.okafor@example.com", "Sam Okafor", "DevPassword!3", cancellationToken);
        var responder2 = await CreateUserAsync("priya.nair@example.com", "Priya Nair", "DevPassword!4", cancellationToken);
        var observer = await CreateUserAsync("lee.tanaka@example.com", "Lee Tanaka", "DevPassword!5", cancellationToken);

        var workspace = new Workspace("Northwind Operations", "northwind-ops", owner.Id);
        _db.Workspaces.Add(workspace);

        _db.WorkspaceMembers.AddRange(
            new WorkspaceMember(workspace.Id, owner.Id, WorkspaceRole.Owner),
            new WorkspaceMember(workspace.Id, commander.Id, WorkspaceRole.IncidentCommander),
            new WorkspaceMember(workspace.Id, responder1.Id, WorkspaceRole.Responder),
            new WorkspaceMember(workspace.Id, responder2.Id, WorkspaceRole.Responder),
            new WorkspaceMember(workspace.Id, observer.Id, WorkspaceRole.Observer));

        var platformTeam = new Team(workspace.Id, "Platform Engineering", "Owns core infrastructure and shared services.");
        platformTeam.AddMember(commander.Id);
        platformTeam.AddMember(responder1.Id);

        var paymentsTeam = new Team(workspace.Id, "Payments", "Owns checkout and billing systems.");
        paymentsTeam.AddMember(responder2.Id);

        _db.Teams.AddRange(platformTeam, paymentsTeam);

        var apiGateway = new Service(workspace.Id, "API Gateway", "Public edge routing for all customer traffic.", platformTeam.Id, ServiceCriticality.Critical);
        apiGateway.Update(apiGateway.Name, apiGateway.Description, platformTeam.Id, ServiceCriticality.Critical,
            "https://git.example.com/platform/api-gateway", "https://docs.example.com/api-gateway", "https://docs.example.com/runbooks/api-gateway", true);

        var checkoutService = new Service(workspace.Id, "Checkout Service", "Handles cart and order placement.", paymentsTeam.Id, ServiceCriticality.High);
        checkoutService.Update(checkoutService.Name, checkoutService.Description, paymentsTeam.Id, ServiceCriticality.High,
            "https://git.example.com/payments/checkout", "https://docs.example.com/checkout", null, true);

        var billingService = new Service(workspace.Id, "Billing Service", "Processes invoices and payment capture.", paymentsTeam.Id, ServiceCriticality.High);

        _db.Services.AddRange(apiGateway, checkoutService, billingService);
        checkoutService.AddDependency(apiGateway.Id);
        billingService.AddDependency(checkoutService.Id);

        var runbook = new Runbook(workspace.Id, "API Gateway Elevated Latency", "Standard triage steps for gateway latency incidents.", apiGateway.Id);
        runbook.AddStep("Confirm alert scope", "Check the gateway dashboard to confirm which regions and routes are affected.", true, "Responder", 1);
        runbook.AddStep("Check recent deploys", "Review the last 2 hours of deploys for the gateway and its dependencies.", true, "TechnicalLead", 2);
        runbook.AddStep("Scale or roll back", "Scale out the affected pods or roll back the suspect deploy.", true, "IncidentCommander", 3);
        runbook.AddStep("Notify customer support", "Post an internal summary for the support team.", false, "CommunicationsLead", 4);
        _db.Runbooks.Add(runbook);

        var escalationPolicy = new EscalationPolicy(workspace.Id, "Critical Incident Escalation", "Escalates unacknowledged SEV1/SEV2 incidents.", null);
        escalationPolicy.AddLevel(1, TimeSpan.FromMinutes(5), platformTeam.Id,
            new[] { WorkspaceRole.IncidentCommander }, Array.Empty<Guid>(), EscalationRepeatPolicy.None);
        escalationPolicy.AddLevel(2, TimeSpan.FromMinutes(15), platformTeam.Id,
            new[] { WorkspaceRole.Administrator, WorkspaceRole.Owner }, Array.Empty<Guid>(), EscalationRepeatPolicy.RepeatUntilAcknowledged);
        _db.EscalationPolicies.Add(escalationPolicy);

        var numbers = new IncidentNumberCounter(workspace.Id, 2026);
        _db.IncidentNumberCounters.Add(numbers);
        var pastIncident = Incident.Create(workspace.Id, $"INC-2026-{numbers.Increment():000000}", "Checkout latency spike during flash sale",
            "Checkout response times exceeded 4s for roughly 20 minutes during a promotional event.",
            IncidentSeverity.SEV2, owner.Id, "Automated alert (latency)", new[] { checkoutService.Id }, DateTimeOffset.UtcNow.AddDays(-6));
        pastIncident.AddResponder(commander.Id, ResponderRole.IncidentCommander);
        pastIncident.AssignCommander(commander.Id);
        pastIncident.AddResponder(responder2.Id, ResponderRole.Responder);
        pastIncident.ChangeStatus(IncidentStatus.Investigating, commander.Id);
        pastIncident.ChangeStatus(IncidentStatus.Identified, commander.Id);
        pastIncident.ChangeStatus(IncidentStatus.Monitoring, commander.Id);
        pastIncident.ChangeStatus(IncidentStatus.Resolved, commander.Id, resolutionSummary: "Scaled checkout pods and cleared the request backlog.");
        pastIncident.ChangeStatus(IncidentStatus.Closed, commander.Id, finalSummary: "Root cause was insufficient autoscaling headroom; capacity policy updated.");
        _db.Incidents.Add(pastIncident);

        var activeIncident = Incident.Create(workspace.Id, $"INC-2026-{numbers.Increment():000000}", "API Gateway elevated 5xx errors",
            "Gateway is returning intermittent 502s for the EU region.", IncidentSeverity.SEV1, commander.Id,
            "PagerDuty alert", new[] { apiGateway.Id }, DateTimeOffset.UtcNow.AddMinutes(-40));
        activeIncident.AddResponder(commander.Id, ResponderRole.IncidentCommander);
        activeIncident.AssignCommander(commander.Id);
        activeIncident.AddResponder(responder1.Id, ResponderRole.TechnicalLead);
        activeIncident.ChangeStatus(IncidentStatus.Investigating, commander.Id);
        _db.Incidents.Add(activeIncident);

        var task1 = IncidentTask.Create(activeIncident.Id, workspace.Id, "Roll back gateway deploy v482", "Suspect deploy correlates with error spike.",
            IncidentTaskPriority.Urgent, responder1.Id, DateTimeOffset.UtcNow.AddMinutes(15), commander.Id);
        var task2 = IncidentTask.Create(activeIncident.Id, workspace.Id, "Notify EU customers via status page", null,
            IncidentTaskPriority.High, null, DateTimeOffset.UtcNow.AddMinutes(30), commander.Id);
        _db.IncidentTasks.AddRange(task1, task2);

        await _db.SaveChangesAsync(cancellationToken);
        Console.WriteLine("Development seed data created.");
        Console.WriteLine("Sample login: avery.chen@example.com / DevPassword!1 (Owner)");
    }

    private async Task<User> CreateUserAsync(string email, string displayName, string password, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var identityUser = new ApplicationUser { Id = id, UserName = email, Email = email, DisplayName = displayName, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(identityUser, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        var domainUser = new User(id, email, displayName);
        _db.DomainUsers.Add(domainUser);
        return domainUser;
    }
}
