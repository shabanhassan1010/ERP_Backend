#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Companies.Queries;

public class CompanyQueryHandler :
    IRequestHandler<GetCompaniesQuery, PagedResult<CompanyResponse>>,
    IRequestHandler<GetCompanyQuery, CompanyResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public CompanyQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CompanyResponse>> Handle(GetCompaniesQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Companies.GetPageAsync(request, cancellationToken);
    }

    public async Task<CompanyResponse> Handle(GetCompanyQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Companies.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This company does not exist.");
    }
}
