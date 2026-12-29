#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Branches.Queries;

public class GetBranchesQuery : PagedQuery, IRequest<PagedResult<BranchResponse>>
{
    public int? CompanyId { get; set; }   // empty = the branches of all companies
}

public class GetBranchesQueryValidator : AbstractValidator<GetBranchesQuery>
{
    public GetBranchesQueryValidator() => Include(new PagedQueryValidator());
}

public record GetBranchQuery(int Id) : IRequest<BranchResponse>;
