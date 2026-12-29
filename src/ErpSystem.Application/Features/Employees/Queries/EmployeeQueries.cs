#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Queries;

public class GetEmployeesQuery : PagedQuery, IRequest<PagedResult<EmployeeResponse>>
{
    public int? CompanyId { get; set; }
    public int? DepartmentId { get; set; }
    public bool? HasLogin { get; set; }   // false = still needs a login
}

public class GetEmployeesQueryValidator : AbstractValidator<GetEmployeesQuery>
{
    public GetEmployeesQueryValidator() => Include(new PagedQueryValidator());
}

public record GetEmployeeQuery(int Id) : IRequest<EmployeeResponse>;

// The list "reports to" of the form. The screen asks for it after HR chooses the department and the job title.
public class GetPossibleManagersQuery : IRequest<List<PossibleManagerResponse>>
{
    public int DepartmentId { get; set; }
    public int JobTitleId { get; set; }
}
