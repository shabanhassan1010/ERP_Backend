#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.JobTitles.Queries;

public class GetJobTitlesQuery : PagedQuery, IRequest<PagedResult<JobTitleResponse>>
{
}

public class GetJobTitlesQueryValidator : AbstractValidator<GetJobTitlesQuery>
{
    public GetJobTitlesQueryValidator() => Include(new PagedQueryValidator());
}

public record GetJobTitleQuery(int Id) : IRequest<JobTitleResponse>;
