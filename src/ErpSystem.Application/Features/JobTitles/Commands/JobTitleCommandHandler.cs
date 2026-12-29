#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.JobTitles.Commands;

public class JobTitleCommandHandler :
    IRequestHandler<CreateJobTitleCommand, JobTitleResponse>,
    IRequestHandler<UpdateJobTitleCommand, JobTitleResponse>,
    IRequestHandler<SetJobTitleActiveCommand, JobTitleResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;

    public JobTitleCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    #endregion

    #region Create
    public async Task<JobTitleResponse> Handle(CreateJobTitleCommand request, CancellationToken cancellationToken)
    {
        var jobTitle = new JobTitle();
        await FillAsync(jobTitle, request, cancellationToken);

        _unitOfWork.JobTitles.Add(jobTitle);
        return await SaveAsync(jobTitle, cancellationToken);
    }
    #endregion

    #region Update
    public async Task<JobTitleResponse> Handle(UpdateJobTitleCommand request, CancellationToken cancellationToken)
    {
        var jobTitle = await FindAsync(request.Id, cancellationToken);

        // The position decides who these people report to, so it can't change behind their back. HR makes a new title instead.
        // Employees who left count too: the database keeps their position equal to the one of the title.
        if (request.PositionLevel != jobTitle.PositionLevel)
        {
            var employees = await _unitOfWork.JobTitles.CountEmployeesAsync(jobTitle.JobTitleId, activeOnly: false, cancellationToken);
            if (employees > 0)
                throw new BusinessException($"The position can't change, because employees have this job title: {employees}. Add a new job title instead.");
        }

        await FillAsync(jobTitle, request, cancellationToken);
        return await SaveAsync(jobTitle, cancellationToken);
    }
    #endregion

    #region Activate and deactivate
    public async Task<JobTitleResponse> Handle(SetJobTitleActiveCommand request, CancellationToken cancellationToken)
    {
        var jobTitle = await FindAsync(request.Id, cancellationToken);

        if (!request.IsActive)
        {
            var employees = await _unitOfWork.JobTitles.CountEmployeesAsync(jobTitle.JobTitleId, activeOnly: true, cancellationToken);
            if (employees > 0)
                throw new BusinessException($"This job title can't be deactivated. Active employees have it: {employees}.");
        }

        jobTitle.IsActive = request.IsActive;
        return await SaveAsync(jobTitle, cancellationToken);
    }
    #endregion

    #region Private Methods
    private async Task<JobTitle> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _unitOfWork.JobTitles.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("This job title does not exist.");
    }

    // Checks the fields, then copies them. JobTitleId is 0 for a new job title.
    private async Task FillAsync(JobTitle jobTitle, JobTitleFields fields, CancellationToken cancellationToken)
    {
        var name = fields.NameEn.Trim();
        if (await _unitOfWork.JobTitles.NameExistsAsync(name, exceptId: jobTitle.JobTitleId, cancellationToken))
            throw new ConflictException($"There is already a job title with the name {name}.");

        jobTitle.NameEn = name;
        jobTitle.NameAr = fields.NameAr.TrimToNull();
        jobTitle.PositionLevel = fields.PositionLevel;
    }

    private async Task<JobTitleResponse> SaveAsync(JobTitle jobTitle, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await _unitOfWork.JobTitles.GetAsync(jobTitle.JobTitleId, cancellationToken))!;
    }
    #endregion
}
