namespace RealtimeOps.Application.Teams;

public sealed record TeamDto(Guid Id, string Name, string? Description, Guid? TeamLeadUserId, bool IsActive, IReadOnlyList<TeamMemberDto> Members);

public sealed record TeamMemberDto(Guid UserId, string DisplayName, string Email);

public sealed record CreateTeamRequest(string Name, string? Description, Guid? TeamLeadUserId);

public sealed record UpdateTeamRequest(string Name, string? Description, Guid? TeamLeadUserId, bool IsActive);
