#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Departments.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Departments.Queries;

public class GetDepartmentsQuery : PagedQuery, IRequest<PagedResult<DepartmentResponse>>
{
    public int? CompanyId { get; set; }   // empty = the departments of all companies
    public int? BranchId { get; set; }
}

public class GetDepartmentsQueryValidator : AbstractValidator<GetDepartmentsQuery>
{
    public GetDepartmentsQueryValidator() => Include(new PagedQueryValidator());
}

public record GetDepartmentQuery(int Id) : IRequest<DepartmentResponse>;
