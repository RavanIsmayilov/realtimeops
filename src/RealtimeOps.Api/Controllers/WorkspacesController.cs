using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Workspaces;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Api.Controllers;

public class WorkspacesController : ApiControllerBase
{
    private readonly IWorkspaceService _workspaceService;

    public WorkspacesController(IWorkspaceService workspaceService) => _workspaceService = workspaceService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkspaceDto>>> GetMine(CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.GetForUserAsync(CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<WorkspaceDto>> Create(CreateWorkspaceRequest request, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.CreateAsync(CurrentUserId, request, cancellationToken));

    [HttpGet("{workspaceId:guid}")]
    public async Task<ActionResult<WorkspaceDto>> GetById(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.GetByIdAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpGet("{workspaceId:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<WorkspaceMemberDto>>> GetMembers(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.GetMembersAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpPost("{workspaceId:guid}/invitations")]
    public async Task<ActionResult<WorkspaceInvitationDto>> Invite(Guid workspaceId, InviteMemberRequest request, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.InviteMemberAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPost("invitations/{token}/accept")]
    public async Task<IActionResult> AcceptInvitation(string token, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.AcceptInvitationAsync(token, CurrentUserId, cancellationToken));

    [HttpPut("{workspaceId:guid}/members/{memberUserId:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid workspaceId, Guid memberUserId, ChangeMemberRoleRequest request, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.ChangeMemberRoleAsync(workspaceId, CurrentUserId, memberUserId, request.Role, cancellationToken));

    [HttpDelete("{workspaceId:guid}/members/{memberUserId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid workspaceId, Guid memberUserId, CancellationToken cancellationToken) =>
        FromResult(await _workspaceService.RemoveMemberAsync(workspaceId, CurrentUserId, memberUserId, cancellationToken));
}
