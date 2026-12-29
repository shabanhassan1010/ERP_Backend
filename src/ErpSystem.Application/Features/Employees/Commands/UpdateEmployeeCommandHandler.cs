#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Commands;

public class UpdateEmployeeCommandHandler : IRequestHandler<UpdateEmployeeCommand, EmployeeResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;

    public UpdateEmployeeCommandHandler(IUnitOfWork unitOfWork, ReportingLine reportingLine)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
    }
    #endregion

    public async Task<EmployeeResponse> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _unitOfWork.Employees.FindAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.");

        // 1. Another job title, but only in the same position. A promotion also changes who reports to whom, so it is its own story.
        if (request.JobTitleId != employee.JobTitleId)
        {
            var jobTitle = await _unitOfWork.JobTitles.FindAsync(request.JobTitleId, cancellationToken);
            if (jobTitle is null || !jobTitle.IsActive)
                throw new BusinessException("The job title does not exist or is not active.");
            if (jobTitle.PositionLevel != employee.PositionLevel)
                throw new BusinessException($"This job title is for the position {jobTitle.PositionLevel}. The employee is {employee.PositionLevel}, and the position can't change here.");

            employee.JobTitleId = jobTitle.JobTitleId;
        }

        // 2. Another manager, from the same list as for a new employee.
        if (request.ManagerEmployeeId != employee.ManagerEmployeeId)
        {
            var manager = await _reportingLine.ChooseAsync(employee.CompanyId, employee.DepartmentId, employee.PositionLevel, request.ManagerEmployeeId, cancellationToken);
            employee.ManagerEmployeeId = manager?.EmployeeId;
            employee.ManagerLevel = manager?.PositionLevel;
        }

        // 3. The other fields.
        employee.NameEn = request.NameEn.Trim();
        employee.NameAr = request.NameAr.TrimToNull();
        employee.Email = request.Email.TrimToNull();
        employee.HireDate = request.HireDate;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await _unitOfWork.Employees.GetAsync(employee.EmployeeId, cancellationToken))!;   // read again, for the names
    }
}
