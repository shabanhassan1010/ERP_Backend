#region
using ErpSystem.Application.Features.Dashboard.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Dashboard;

// The server decides who sees what. The screen draws the parts that it gets, and hides nothing.
public class DashboardQueryHandler :
    IRequestHandler<GetDashboardQuery, DashboardResponse>,
    IRequestHandler<GetDepartmentDashboardQuery, DepartmentDashboard>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public DashboardQueryHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }
    #endregion

    public async Task<DashboardResponse> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var me = await GetMeAsync(cancellationToken);
        var month = ThisMonth();
        var dashboard = new DashboardResponse { From = month.From, To = month.To };

        // The login roles.
        if (me.Roles.Contains(nameof(AppRole.SystemAdmin)))
            dashboard.Logins = await _unitOfWork.Dashboard.GetLoginsAsync(cancellationToken);
        if (me.Roles.Contains(nameof(AppRole.HrAdmin)))
            dashboard.Companies = await _unitOfWork.Dashboard.GetCompaniesAsync(null, month, cancellationToken);

        // The position. It is read at every request, so after a promotion the next look is already right.
        switch (me.Place?.PositionLevel)
        {
            case PositionLevel.Owner:
                var companyIds = await GetCompanyAndThoseUnderItAsync(me.Place.CompanyId, cancellationToken);
                var companies = await _unitOfWork.Dashboard.GetCompaniesAsync(companyIds, month, cancellationToken);
                dashboard.MyCompanies = companies.OrderByDescending(c => c.CompanyId == me.Place.CompanyId).ToList();   // their own first, the others stay by name
                break;
            case PositionLevel.Manager:
                dashboard.MyDepartment = await _unitOfWork.Dashboard.GetDepartmentAsync(me.Place.DepartmentId, month, cancellationToken);
                break;
            case PositionLevel.Supervisor:
                dashboard.MyTeam = await _unitOfWork.Dashboard.GetTeamAsync(me.Place.EmployeeId, month, cancellationToken);
                break;
        }
        return dashboard;
    }

    public async Task<DepartmentDashboard> Handle(GetDepartmentDashboardQuery request, CancellationToken cancellationToken)
    {
        var me = await GetMeAsync(cancellationToken);
        var department = await _unitOfWork.Departments.GetAsync(request.DepartmentId, cancellationToken);

        // The same answer for "not yours" and "not there", so nobody can find out which departments other companies have.
        if (department is null || !await CanSeeAsync(me, department.CompanyId, department.DepartmentId, cancellationToken))
            throw new NotFoundException("This department does not exist.");

        return (await _unitOfWork.Dashboard.GetDepartmentAsync(request.DepartmentId, ThisMonth(), cancellationToken))!;
    }

    #region Private Methods
    // From the database, not from the token: the position is not in the token.
    private async Task<UserAccess> GetMeAsync(CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetAccessAsync(_currentUser.UserId, cancellationToken)
            ?? throw new AuthenticationFailedException("Your session has ended. Sign in again.");
    }

    private async Task<bool> CanSeeAsync(UserAccess me, int companyId, int departmentId, CancellationToken cancellationToken)
    {
        if (me.Roles.Contains(nameof(AppRole.HrAdmin)))
            return true;

        return me.Place?.PositionLevel switch
        {
            PositionLevel.Owner => (await GetCompanyAndThoseUnderItAsync(me.Place.CompanyId, cancellationToken)).Contains(companyId),
            PositionLevel.Manager => me.Place.DepartmentId == departmentId,
            _ => false
        };
    }

    // Ak-Group gives Ak-Group, AK-Ships and Mahoney, and also what is under those. AK-Ships gives only itself.
    private async Task<List<int>> GetCompanyAndThoseUnderItAsync(int companyId, CancellationToken cancellationToken)
    {
        var parents = await _unitOfWork.Companies.GetParentsAsync(cancellationToken);

        List<int> found = [companyId];
        for (var i = 0; i < found.Count; i++)   // the list grows while we walk, so each found company is asked for its own children too
        {
            var parentId = found[i];
            found.AddRange(parents.Where(p => p.Value == parentId && !found.Contains(p.Key)).Select(p => p.Key).ToList());
        }
        return found;
    }

    // The day of the server, as in DateRules.
    private DateRange ThisMonth()
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        return new DateRange(new DateOnly(today.Year, today.Month, 1), today);
    }
    #endregion
}

public record DateRange(DateOnly From, DateOnly To);   // both days are inside
