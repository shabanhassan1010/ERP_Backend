#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Companies.Queries;

public class GetCompaniesQuery : PagedQuery, IRequest<PagedResult<CompanyResponse>>
{
}

public class GetCompaniesQueryValidator : AbstractValidator<GetCompaniesQuery>
{
    public GetCompaniesQueryValidator() => Include(new PagedQueryValidator());
}

public record GetCompanyQuery(int Id) : IRequest<CompanyResponse>;
