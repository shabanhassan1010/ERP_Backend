#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IEmployeeRepository
{
    // To show
    Task<PagedResult<EmployeeResponse>> GetPageAsync(PagedQuery query, int? companyId, int? departmentId, bool? hasLogin, CancellationToken cancellationToken);
    Task<EmployeeResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // Who can be a manager
    Task<List<PossibleManagerResponse>> GetActiveInDepartmentAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken);
    Task<PossibleManagerResponse?> GetActiveOwnerAsync(int companyId, CancellationToken cancellationToken);

    Task<PositionLevel?> GetPositionOfLoginAsync(Guid userId, CancellationToken cancellationToken);   // null = the login has no employee
    Task<int?> GetFirstActiveIdAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken);   // null = nobody

    // To change
    Task<Employee?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Employee employee);

    // The people of the department who report to somebody higher, only because this position was empty.
    Task<List<Employee>> FindWaitingForAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken);

    // Everybody who reports to this person, also those who left the company.
    Task<List<Employee>> FindReportsAsync(int managerEmployeeId, CancellationToken cancellationToken);

    // The row of HR_EMPLOYEE_EXIT that has no return date yet. null = this person did not leave.
    Task<EmployeeExit?> FindOpenExitAsync(int employeeId, CancellationToken cancellationToken);

    // The latest of three days: hired, came back, or moved to this department. null = none of them is known.
    Task<DateOnly?> GetWorksHereFromAsync(int employeeId, CancellationToken cancellationToken);
    void AddExit(EmployeeExit exit);
    void AddTransfer(EmployeeTransfer transfer);

    // From the database now, not from the employee we read before: an admin may have linked a login in between.
    Task<Guid?> GetLoginIdAsync(int employeeId, CancellationToken cancellationToken);

    // Writes the login in the employee, only if the employee is active and has no login. false = nothing was written.
    Task<bool> TryLinkLoginAsync(int employeeId, Guid userId, CancellationToken cancellationToken);

    // To check
    // Also looks in the old codes of people who moved to another department: a code is never given twice.
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);
}
