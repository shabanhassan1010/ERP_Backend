#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
#endregion

namespace ErpSystem.Application.Features.Employees;

// Who can a person report to? One place for the rule, so the list on the screen and the check when we save are always the same.
public class ReportingLine
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportingLine(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Example: a Support engineer (Employee). We look for supervisors of the department. None? Its managers. None? The owner of the company.
    public async Task<List<PossibleManagerResponse>> GetPossibleManagersAsync(int companyId, int departmentId, PositionLevel level, CancellationToken cancellationToken)
    {
        if (level == PositionLevel.Owner)
            return [];   // the owner reports to nobody

        for (var above = level - 1; above > PositionLevel.Owner; above--)
        {
            var people = await _unitOfWork.Employees.GetActiveInDepartmentAsync(departmentId, above, cancellationToken);
            if (people.Count > 0)
                return people;
        }

        var owner = await _unitOfWork.Employees.GetActiveOwnerAsync(companyId, cancellationToken)
            ?? throw new BusinessException("Record the owner of this company first.");
        return [owner];
    }

    // chosenId = the choice of HR. Empty is fine when only one person fits: that person is taken.
    public async Task<PossibleManagerResponse?> ChooseAsync(int companyId, int departmentId, PositionLevel level, int? chosenId, CancellationToken cancellationToken)
    {
        var people = await GetPossibleManagersAsync(companyId, departmentId, level, cancellationToken);

        if (chosenId is not null)
            return people.Find(p => p.EmployeeId == chosenId)
                ?? throw new BusinessException("This employee can't report to the chosen person. Choose from the list.");

        if (people.Count > 1)
            throw new ValidationException([new ValidationFailure("ManagerEmployeeId", "More than one person fits. Choose who this employee reports to.")]);

        return people.FirstOrDefault();   // null for the owner
    }
}
