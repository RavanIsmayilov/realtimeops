using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Services;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/[controller]")]
public class ServicesController : ApiControllerBase
{
    private readonly IServiceCatalogService _serviceCatalog;

    public ServicesController(IServiceCatalogService serviceCatalog) => _serviceCatalog = serviceCatalog;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetAll(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _serviceCatalog.GetAllAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpGet("{serviceId:guid}")]
    public async Task<ActionResult<ServiceDto>> GetById(Guid workspaceId, Guid serviceId, CancellationToken cancellationToken) =>
        FromResult(await _serviceCatalog.GetByIdAsync(workspaceId, serviceId, CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ServiceDto>> Create(Guid workspaceId, CreateServiceRequest request, CancellationToken cancellationToken) =>
        FromResult(await _serviceCatalog.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPut("{serviceId:guid}")]
    public async Task<ActionResult<ServiceDto>> Update(Guid workspaceId, Guid serviceId, UpdateServiceRequest request, CancellationToken cancellationToken) =>
        FromResult(await _serviceCatalog.UpdateAsync(workspaceId, serviceId, CurrentUserId, request, cancellationToken));
}
