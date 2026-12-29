#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Departments.Queries;

public class DepartmentQueryHandler :
    IRequestHandler<GetDepartmentsQuery, PagedResult<DepartmentResponse>>,
    IRequestHandler<GetDepartmentQuery, DepartmentResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public DepartmentQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<DepartmentResponse>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Departments.GetPageAsync(request, request.CompanyId, request.BranchId, cancellationToken);
    }

    public async Task<DepartmentResponse> Handle(GetDepartmentQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Departments.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This department does not exist.");
    }
}
