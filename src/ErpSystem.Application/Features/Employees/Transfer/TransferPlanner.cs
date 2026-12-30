#region
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Features.Employees.Transfer;

// Checks the rules and finds everybody who is touched by a transfer. It writes nothing.
// The first step shows this plan and the second step follows it, so what HR sees is what is saved.
public class TransferPlanner
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;
    private readonly DepartmentLeads _departmentLeads;

    public TransferPlanner(IUnitOfWork unitOfWork, ReportingLine reportingLine, DepartmentLeads departmentLeads)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
        _departmentLeads = departmentLeads;
    }

    public async Task<TransferPlan> MakeAsync(Employee employee, int departmentId, int jobTitleId, CancellationToken cancellationToken)
    {
        // 1. The rules.
        if (!employee.IsActive)
            throw new BusinessException("This employee is not active.");

        var department = await _unitOfWork.Departments.GetAsync(departmentId, cancellationToken);
        if (department is null || !department.IsActive)
            throw new BusinessException("The department does not exist or is not active.");
        if (department.DepartmentId == employee.DepartmentId)
            throw new BusinessException("This employee works in this department already.");

        var jobTitle = await _unitOfWork.JobTitles.FindAsync(jobTitleId, cancellationToken);
        if (jobTitle is null || !jobTitle.IsActive)
            throw new BusinessException("The job title does not exist or is not active.");
        if (jobTitle.PositionLevel == PositionLevel.Owner || employee.PositionLevel == PositionLevel.Owner)
            throw new BusinessException("The owner of a company can't be changed here.");
        if (jobTitle.PositionLevel == PositionLevel.Manager)
            await _departmentLeads.CheckManagerPlaceIsFreeAsync(department.DepartmentId, cancellationToken);

        // 2. The new department: who fits as the manager, and who was waiting for somebody in this position.
        var plan = new TransferPlan
        {
            Department = department,
            JobTitle = jobTitle,
            PossibleManagers = await _reportingLine.GetPossibleManagersAsync(department.CompanyId, department.DepartmentId, jobTitle.PositionLevel, cancellationToken),
            Waiting = await _unitOfWork.Employees.FindWaitingForAsync(department.DepartmentId, jobTitle.PositionLevel, cancellationToken)
        };

        // 3. The old department: the people under this person stay there, and need another manager.
        foreach (var report in await _unitOfWork.Employees.FindReportsAsync(employee.EmployeeId, cancellationToken))
        {
            if (report.IsActive)
                plan.Reports.Add(new ReportToMove(report, await _reportingLine.GetPossibleManagersAsync(
                    report.CompanyId, report.DepartmentId, report.PositionLevel, cancellationToken, withoutId: employee.EmployeeId)));
            else
                plan.FormerReports.Add(report);
        }

        return plan;
    }
}

public class TransferPlan
{
    public DepartmentResponse Department { get; init; } = null!;
    public JobTitle JobTitle { get; init; } = null!;
    public List<PossibleManagerResponse> PossibleManagers { get; init; } = [];
    public List<Employee> Waiting { get; init; } = [];
    public List<ReportToMove> Reports { get; } = [];
    public List<Employee> FormerReports { get; } = [];   // left the company. Nobody is asked about them
}
