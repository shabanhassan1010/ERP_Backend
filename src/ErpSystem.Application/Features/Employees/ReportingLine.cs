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

    // after = the person who is getting another position. The answer is then as if that change were saved already.
    // withoutId = the person who is leaving.
    // Example: a Support engineer (Employee). We look for supervisors of the department. None? Its managers. None? The owner of the company.
    public async Task<List<PossibleManagerResponse>> GetPossibleManagersAsync(int companyId, int departmentId, PositionLevel level, CancellationToken cancellationToken,
                                                                               PossibleManagerResponse? after = null, int? withoutId = null)
    {
        if (level == PositionLevel.Owner)
            return [];   // the owner reports to nobody

        for (var above = level - 1; above > PositionLevel.Owner; above--)
        {
            var people = await _unitOfWork.Employees.GetActiveInDepartmentAsync(departmentId, above, cancellationToken);
            people.RemoveAll(p => p.EmployeeId == withoutId);
            if (after is not null)
            {
                people.RemoveAll(p => p.EmployeeId == after.EmployeeId);   // not in the old position any more
                if (after.PositionLevel == above)
                    people.Add(after);
            }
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
        return Choose(await GetPossibleManagersAsync(companyId, departmentId, level, cancellationToken), chosenId);
    }

    public static PossibleManagerResponse? Choose(List<PossibleManagerResponse> people, int? chosenId)
    {
        if (chosenId is not null)
            return people.Find(p => p.EmployeeId == chosenId)
                ?? throw new BusinessException("This employee can't report to the chosen person. Choose from the list.");

        if (people.Count > 1)
            throw new ValidationException([new ValidationFailure("ManagerEmployeeId", "More than one person fits. Choose who this employee reports to.")]);

        return people.FirstOrDefault();   // null for the owner
    }
}
