#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class TeamRepository : ITeamRepository
{
    private readonly ErpSystemDbContext _context;

    public TeamRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    public async Task<PagedResult<TeamResponse>> GetPageAsync(PagedQuery query, int? departmentId, int? onlyDepartmentId, CancellationToken cancellationToken)
    {
        var teams = _context.Teams.AsQueryable();

        if (departmentId is not null)
            teams = teams.Where(t => t.DepartmentId == departmentId);

        if (onlyDepartmentId is not null)
            teams = teams.Where(t => t.DepartmentId == onlyDepartmentId);

        if (query.IsActive is not null)
            teams = teams.Where(t => t.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            teams = teams.Where(t => t.NameEn.Contains(search) || t.NameAr!.Contains(search));

        return await teams
            .OrderBy(t => t.NameEn).ThenBy(t => t.TeamId)
            .Select(t => new TeamResponse
            {
                TeamId = t.TeamId,
                NameEn = t.NameEn,
                NameAr = t.NameAr,
                Description = t.Description,
                CompanyId = t.Department.CompanyId,
                CompanyName = t.Department.Company.NameEn,
                DepartmentId = t.DepartmentId,
                DepartmentName = t.Department.NameEn,
                IsActive = t.IsActive,
                DeactivatedAt = t.DeactivatedAt,
                KeyPersonEmployeeId = t.Members.Where(m => m.ValidTo == null && m.Role == TeamRoleCode.KeyPerson).Select(m => (int?)m.EmployeeId).FirstOrDefault(),
                KeyPersonName = t.Members.Where(m => m.ValidTo == null && m.Role == TeamRoleCode.KeyPerson).Select(m => m.Employee.NameEn).FirstOrDefault(),
                MemberCount = t.Members.Count(m => m.ValidTo == null)
            })
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<TeamDetailsResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var team = await _context.Teams
            .Where(t => t.TeamId == id)
            .Select(t => new TeamDetailsResponse
            {
                TeamId = t.TeamId,
                NameEn = t.NameEn,
                NameAr = t.NameAr,
                Description = t.Description,
                CompanyId = t.Department.CompanyId,
                CompanyName = t.Department.Company.NameEn,
                DepartmentId = t.DepartmentId,
                DepartmentName = t.Department.NameEn,
                IsActive = t.IsActive,
                DeactivatedAt = t.DeactivatedAt,
                RowVersion = t.RowVersion,
                DeactivatedByName = t.DeactivatedByEmployee!.NameEn,
                DeactivationReason = t.DeactivationReason,
                Members = t.Members
                    .Where(m => m.ValidTo == null)
                    .OrderByDescending(m => m.Role).ThenBy(m => m.Employee.NameEn).ThenBy(m => m.EmployeeId)
                    .Select(m => new TeamMemberResponse
                    {
                        EmployeeId = m.EmployeeId,
                        EmployeeCode = m.Employee.EmployeeCode,
                        NameEn = m.Employee.NameEn,
                        JobTitleName = m.Employee.JobTitle.NameEn,
                        IsKeyPerson = m.Role == TeamRoleCode.KeyPerson
                    }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (team is null)
            return null;

        var keyPerson = team.Members.Find(m => m.IsKeyPerson);
        team.KeyPersonEmployeeId = keyPerson?.EmployeeId;
        team.KeyPersonName = keyPerson?.NameEn;
        team.MemberCount = team.Members.Count;
        return team;
    }

    public async Task<List<PossibleMemberResponse>> GetPossibleMembersAsync(int teamId, int departmentId, CancellationToken cancellationToken)
    {
        // A smaller number is a higher position, so > Manager means supervisors and employees.
        return await _context.Employees
            .Where(e => e.DepartmentId == departmentId && e.IsActive && e.PositionLevel > PositionLevel.Manager)
            .Where(e => !_context.TeamMembers.Any(m => m.TeamId == teamId && m.EmployeeId == e.EmployeeId && m.ValidTo == null))
            .OrderBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .Select(e => new PossibleMemberResponse
            {
                EmployeeId = e.EmployeeId,
                EmployeeCode = e.EmployeeCode,
                NameEn = e.NameEn,
                JobTitleName = e.JobTitle.NameEn,
                PositionLevel = e.PositionLevel
            })
            .ToListAsync(cancellationToken);
    }
    #endregion

    #region To change
    public async Task<Team?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Teams
            .Include(t => t.Members.Where(m => m.ValidTo == null))
            .FirstOrDefaultAsync(t => t.TeamId == id, cancellationToken);
    }

    public async Task<List<TeamMember>> FindCurrentMembershipsAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _context.TeamMembers
            .Include(m => m.Team)
            .Where(m => m.EmployeeId == employeeId && m.ValidTo == null)
            .OrderBy(m => m.Team.NameEn)
            .ToListAsync(cancellationToken);
    }

    public void Add(Team team)
    {
        _context.Teams.Add(team);
    }
    #endregion

    #region To check
    public async Task<bool> ActiveNameExistsAsync(int departmentId, string nameEn, int exceptId, CancellationToken cancellationToken)
    {
        return await _context.Teams.AnyAsync(t => t.DepartmentId == departmentId && t.NameEn == nameEn && t.IsActive && t.TeamId != exceptId, cancellationToken);
    }
    #endregion
}
