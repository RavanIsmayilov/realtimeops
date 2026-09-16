using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using DomainService = RealtimeOps.Domain.Entities.Service;

namespace RealtimeOps.Application.Services;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IAuditWriter _audit;

    public ServiceCatalogService(IApplicationDbContext db, IWorkspaceAccessService access, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _audit = audit;
    }

    public async Task<Result<IReadOnlyList<ServiceDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var services = await _db.Services.AsNoTracking().Where(s => s.WorkspaceId == workspaceId).Include(s => s.Dependencies).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<ServiceDto>>(services.Select(ToDto).ToList());
    }

    public async Task<Result<ServiceDto>> GetByIdAsync(Guid workspaceId, Guid serviceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var service = await _db.Services.AsNoTracking().Include(s => s.Dependencies)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.WorkspaceId == workspaceId, cancellationToken);
        return service is null ? Result.Failure<ServiceDto>(Error.NotFound("Service not found.")) : Result.Success(ToDto(service));
    }

    public async Task<Result<ServiceDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateServiceRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageServices, cancellationToken);

        var service = new DomainService(workspaceId, request.Name, request.Description, request.OwningTeamId, request.Criticality);
        service.Update(request.Name, request.Description, request.OwningTeamId, request.Criticality,
            request.RepositoryUrl, request.DocumentationUrl, request.RunbookUrl, true);

        _db.Services.Add(service);
        _audit.Record(workspaceId, "ServiceCreated", nameof(DomainService), service.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(service));
    }

    public async Task<Result<ServiceDto>> UpdateAsync(Guid workspaceId, Guid serviceId, Guid actorUserId, UpdateServiceRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageServices, cancellationToken);

        var service = await _db.Services.Include(s => s.Dependencies).FirstOrDefaultAsync(s => s.Id == serviceId && s.WorkspaceId == workspaceId, cancellationToken);
        if (service is null) return Result.Failure<ServiceDto>(Error.NotFound("Service not found."));

        service.Update(request.Name, request.Description, request.OwningTeamId, request.Criticality,
            request.RepositoryUrl, request.DocumentationUrl, request.RunbookUrl, request.IsActive);

        foreach (var existing in service.Dependencies.Select(d => d.DependsOnServiceId).Except(request.DependsOnServiceIds).ToList())
            service.RemoveDependency(existing);
        foreach (var newDep in request.DependsOnServiceIds.Except(service.Dependencies.Select(d => d.DependsOnServiceId)).ToList())
            service.AddDependency(newDep);

        _audit.Record(workspaceId, "ServiceUpdated", nameof(DomainService), service.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(service));
    }

    private static ServiceDto ToDto(DomainService s) => new(s.Id, s.Name, s.Description, s.OwningTeamId, s.Criticality,
        s.RepositoryUrl, s.DocumentationUrl, s.RunbookUrl, s.IsActive,
        s.Dependencies.Select(d => d.DependsOnServiceId).ToList(), s.CreatedAtUtc, s.UpdatedAtUtc);
}
