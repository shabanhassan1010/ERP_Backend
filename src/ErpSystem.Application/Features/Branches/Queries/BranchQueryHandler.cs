#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Branches.Queries;

public class BranchQueryHandler :
    IRequestHandler<GetBranchesQuery, PagedResult<BranchResponse>>,
    IRequestHandler<GetBranchQuery, BranchResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public BranchQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<BranchResponse>> Handle(GetBranchesQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Branches.GetPageAsync(request, request.CompanyId, cancellationToken);
    }

    public async Task<BranchResponse> Handle(GetBranchQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Branches.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This branch does not exist.");
    }
}
