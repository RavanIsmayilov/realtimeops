using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Teams;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/[controller]")]
public class TeamsController : ApiControllerBase
{
    private readonly ITeamService _teamService;

    public TeamsController(ITeamService teamService) => _teamService = teamService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TeamDto>>> GetAll(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _teamService.GetAllAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpGet("{teamId:guid}")]
    public async Task<ActionResult<TeamDto>> GetById(Guid workspaceId, Guid teamId, CancellationToken cancellationToken) =>
        FromResult(await _teamService.GetByIdAsync(workspaceId, teamId, CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TeamDto>> Create(Guid workspaceId, CreateTeamRequest request, CancellationToken cancellationToken) =>
        FromResult(await _teamService.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPut("{teamId:guid}")]
    public async Task<ActionResult<TeamDto>> Update(Guid workspaceId, Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken) =>
        FromResult(await _teamService.UpdateAsync(workspaceId, teamId, CurrentUserId, request, cancellationToken));

    [HttpPost("{teamId:guid}/members/{memberUserId:guid}")]
    public async Task<IActionResult> AddMember(Guid workspaceId, Guid teamId, Guid memberUserId, CancellationToken cancellationToken) =>
        FromResult(await _teamService.AddMemberAsync(workspaceId, teamId, CurrentUserId, memberUserId, cancellationToken));

    [HttpDelete("{teamId:guid}/members/{memberUserId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid workspaceId, Guid teamId, Guid memberUserId, CancellationToken cancellationToken) =>
        FromResult(await _teamService.RemoveMemberAsync(workspaceId, teamId, CurrentUserId, memberUserId, cancellationToken));
}
