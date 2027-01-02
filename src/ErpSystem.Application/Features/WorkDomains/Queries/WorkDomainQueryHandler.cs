#region
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.WorkDomains.Queries;

public class WorkDomainQueryHandler :
    IRequestHandler<GetWorkDomainsQuery, List<WorkDomainResponse>>,
    IRequestHandler<GetWorkDomainQuery, WorkDomainDetailsResponse>,
    IRequestHandler<GetPossibleStaffQuery, List<PossibleStaffResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly WorkDomainAccess _access;

    public WorkDomainQueryHandler(IUnitOfWork unitOfWork, WorkDomainAccess access)
    {
        _unitOfWork = unitOfWork;
        _access = access;
    }

    public async Task<List<WorkDomainResponse>> Handle(GetWorkDomainsQuery request, CancellationToken cancellationToken)
    {
        var me = await _access.GetMeAsync(cancellationToken);
        if (WorkDomainAccess.IsSystemAdmin(me))
            return await _unitOfWork.WorkDomains.GetAllAsync(onlyDepartmentId: null, cancellationToken);

        // The manager and the setup admin see their own department.
        if (me.Place is not { HasWorkDomain: true })
            throw new ForbiddenException("Only the system admin, and the manager and setup admin of a department, can see this.");
        return await _unitOfWork.WorkDomains.GetAllAsync(me.Place.DepartmentId, cancellationToken);
    }

    public async Task<WorkDomainDetailsResponse> Handle(GetWorkDomainQuery request, CancellationToken cancellationToken)
    {
        return await _access.GetAsync(request.Id, cancellationToken);
    }

    public async Task<List<PossibleStaffResponse>> Handle(GetPossibleStaffQuery request, CancellationToken cancellationToken)
    {
        var domain = await _access.GetAsync(request.WorkDomainId, cancellationToken);
        if (!domain.CanEditStaff)
            throw new ForbiddenException("Only the manager of the department and the system admin can name these people.");
        return await _unitOfWork.WorkDomains.GetPossibleStaffAsync(domain.DepartmentId, cancellationToken);
    }
}
