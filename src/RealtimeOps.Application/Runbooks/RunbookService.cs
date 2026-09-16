using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Runbooks;

public class RunbookService : IRunbookService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IAuditWriter _audit;

    public RunbookService(IApplicationDbContext db, IWorkspaceAccessService access, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _audit = audit;
    }

    public async Task<Result<IReadOnlyList<RunbookDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var runbooks = await _db.Runbooks.AsNoTracking().Include(r => r.Steps).Where(r => r.WorkspaceId == workspaceId).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<RunbookDto>>(runbooks.Select(ToDto).ToList());
    }

    public async Task<Result<RunbookDto>> GetByIdAsync(Guid workspaceId, Guid runbookId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var runbook = await _db.Runbooks.AsNoTracking().Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == runbookId && r.WorkspaceId == workspaceId, cancellationToken);
        return runbook is null ? Result.Failure<RunbookDto>(Error.NotFound("Runbook not found.")) : Result.Success(ToDto(runbook));
    }

    public async Task<Result<RunbookDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateRunbookRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageRunbooks, cancellationToken);

        var runbook = new Runbook(workspaceId, request.Name, request.Description, request.ServiceId);
        foreach (var step in request.Steps.OrderBy(s => s.SortOrder))
            runbook.AddStep(step.Title, step.Instructions, step.IsRequired, step.DefaultOwnerRole, step.SortOrder);

        _db.Runbooks.Add(runbook);
        _audit.Record(workspaceId, "RunbookCreated", nameof(Runbook), runbook.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(runbook));
    }

    public async Task<Result<RunbookDto>> UpdateAsync(Guid workspaceId, Guid runbookId, Guid actorUserId, UpdateRunbookRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageRunbooks, cancellationToken);

        var runbook = await _db.Runbooks.Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == runbookId && r.WorkspaceId == workspaceId, cancellationToken);
        if (runbook is null) return Result.Failure<RunbookDto>(Error.NotFound("Runbook not found."));

        runbook.Update(request.Name, request.Description, request.ServiceId, request.IsActive);
        foreach (var step in runbook.Steps.ToList()) runbook.RemoveStep(step.Id);
        foreach (var step in request.Steps.OrderBy(s => s.SortOrder))
            runbook.AddStep(step.Title, step.Instructions, step.IsRequired, step.DefaultOwnerRole, step.SortOrder);

        _audit.Record(workspaceId, "RunbookUpdated", nameof(Runbook), runbook.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(runbook));
    }

    private static RunbookDto ToDto(Runbook r) => new(r.Id, r.Name, r.Description, r.ServiceId, r.VersionNumber, r.IsActive,
        r.Steps.Select(s => new RunbookStepDto(s.Id, s.Title, s.Instructions, s.IsRequired, s.DefaultOwnerRole, s.SortOrder)).ToList());
}
