#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.JobTitles.Queries;

public class JobTitleQueryHandler :
    IRequestHandler<GetJobTitlesQuery, PagedResult<JobTitleResponse>>,
    IRequestHandler<GetJobTitleQuery, JobTitleResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public JobTitleQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<JobTitleResponse>> Handle(GetJobTitlesQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.JobTitles.GetPageAsync(request, cancellationToken);
    }

    public async Task<JobTitleResponse> Handle(GetJobTitleQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.JobTitles.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This job title does not exist.");
    }
}
