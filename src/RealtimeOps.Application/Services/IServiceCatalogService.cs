using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Services;

public interface IServiceCatalogService
{
    Task<Result<IReadOnlyList<ServiceDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<ServiceDto>> GetByIdAsync(Guid workspaceId, Guid serviceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<ServiceDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateServiceRequest request, CancellationToken cancellationToken);
    Task<Result<ServiceDto>> UpdateAsync(Guid workspaceId, Guid serviceId, Guid actorUserId, UpdateServiceRequest request, CancellationToken cancellationToken);
}
