#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Queries;

public class EmployeeQueryHandler :
    IRequestHandler<GetEmployeesQuery, PagedResult<EmployeeResponse>>,
    IRequestHandler<GetEmployeeQuery, EmployeeResponse>,
    IRequestHandler<GetPossibleManagersQuery, List<PossibleManagerResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;

    public EmployeeQueryHandler(IUnitOfWork unitOfWork, ReportingLine reportingLine)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
    }

    public async Task<PagedResult<EmployeeResponse>> Handle(GetEmployeesQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Employees.GetPageAsync(request, request.CompanyId, request.DepartmentId, request.HasLogin, cancellationToken);
    }

    public async Task<EmployeeResponse> Handle(GetEmployeeQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Employees.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.");
    }

    public async Task<List<PossibleManagerResponse>> Handle(GetPossibleManagersQuery request, CancellationToken cancellationToken)
    {
        var department = await _unitOfWork.Departments.GetAsync(request.DepartmentId, cancellationToken)
            ?? throw new NotFoundException("This department does not exist.");
        var jobTitle = await _unitOfWork.JobTitles.GetAsync(request.JobTitleId, cancellationToken)
            ?? throw new NotFoundException("This job title does not exist.");

        return await _reportingLine.GetPossibleManagersAsync(department.CompanyId, department.DepartmentId, jobTitle.PositionLevel, cancellationToken);
    }
}
