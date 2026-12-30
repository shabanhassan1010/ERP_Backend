#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Features.Employees.ChangePosition;

// Checks the rules and finds everybody who is touched by a promotion. It writes nothing.
// The first step shows this plan and the second step follows it, so what HR sees is what is saved.
public class PositionChangePlanner
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;
    private readonly DepartmentLeads _departmentLeads;

    public PositionChangePlanner(IUnitOfWork unitOfWork, ReportingLine reportingLine, DepartmentLeads departmentLeads)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
        _departmentLeads = departmentLeads;
    }

    public async Task<PositionChangePlan> MakeAsync(Employee employee, int jobTitleId, CancellationToken cancellationToken)
    {
        // 1. The rules.
        if (!employee.IsActive)
            throw new BusinessException("This employee is not active.");

        var jobTitle = await _unitOfWork.JobTitles.FindAsync(jobTitleId, cancellationToken);
        if (jobTitle is null || !jobTitle.IsActive)
            throw new BusinessException("The job title does not exist or is not active.");

        var newLevel = jobTitle.PositionLevel;
        if (newLevel == employee.PositionLevel)
            throw new BusinessException($"This job title is also for the position {newLevel}. Change it with Edit.");
        if (newLevel == PositionLevel.Owner || employee.PositionLevel == PositionLevel.Owner)
            throw new BusinessException("The owner of a company can't be changed here.");
        if (newLevel == PositionLevel.Manager)
            await _departmentLeads.CheckManagerPlaceIsFreeAsync(employee.DepartmentId, cancellationToken);

        // 2. Who can report to whom, as if the change were saved already.
        var after = new PossibleManagerResponse
        {
            EmployeeId = employee.EmployeeId,
            EmployeeCode = employee.EmployeeCode,
            NameEn = employee.NameEn,
            PositionLevel = newLevel
        };
        Task<List<PossibleManagerResponse>> GetPossibleAsync(Employee person, PositionLevel level) =>
            _reportingLine.GetPossibleManagersAsync(person.CompanyId, person.DepartmentId, level, cancellationToken, after);

        var plan = new PositionChangePlan { JobTitle = jobTitle, PossibleManagers = await GetPossibleAsync(employee, newLevel) };

        // 3. The people under this person now.
        foreach (var report in await _unitOfWork.Employees.FindReportsAsync(employee.EmployeeId, cancellationToken))
        {
            if (report.IsActive)
                plan.Reports.Add(new ReportToMove(report, await GetPossibleAsync(report, report.PositionLevel)));
            else
                plan.FormerReports.Add(report);
        }

        // 4. The people who were waiting for somebody in this position.
        var waiting = await _unitOfWork.Employees.FindWaitingForAsync(employee.DepartmentId, newLevel, cancellationToken);
        plan.Waiting.AddRange(waiting.Where(e => e.EmployeeId != employee.EmployeeId && e.ManagerEmployeeId != employee.EmployeeId));

        return plan;
    }
}

public class PositionChangePlan
{
    public JobTitle JobTitle { get; init; } = null!;
    public List<PossibleManagerResponse> PossibleManagers { get; init; } = [];
    public List<ReportToMove> Reports { get; } = [];
    public List<Employee> FormerReports { get; } = [];   // left the company. Nobody is asked about them
    public List<Employee> Waiting { get; } = [];
}

public record ReportToMove(Employee Employee, List<PossibleManagerResponse> PossibleManagers);
