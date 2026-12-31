using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Domain.Models.Teams;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface ITeamRepository
{
    // To show
    // onlyDepartmentId = the department of a manager or a supervisor. null = HR, who sees all of them.
    Task<PagedResult<TeamResponse>> GetPageAsync(PagedQuery query, int? departmentId, int? onlyDepartmentId, CancellationToken cancellationToken);
    Task<TeamDetailsResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // The active supervisors and employees of the department who are not in the team.
    Task<List<PossibleMemberResponse>> GetPossibleMembersAsync(int teamId, int departmentId, CancellationToken cancellationToken);

    // To change
    Task<Team?> FindAsync(int id, CancellationToken cancellationToken);   // Members = only those of today
    Task<List<TeamMember>> FindCurrentMembershipsAsync(int employeeId, CancellationToken cancellationToken);   // each with its team
    void Add(Team team);

    // To check
    Task<bool> ActiveNameExistsAsync(int departmentId, string nameEn, int exceptId, CancellationToken cancellationToken);
}
