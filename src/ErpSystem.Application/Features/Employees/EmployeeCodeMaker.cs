using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Interfaces;

namespace ErpSystem.Application.Features.Employees;

// The code of a new employee, and the new code of somebody who moves to another department.
public class EmployeeCodeMaker
{
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeCodeMaker(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Call it inside a transaction: taking the number locks the department until the end.
    // HO + IT + 1 = HO-IT-001. After 999 comes 1000.
    public async Task<string> MakeAsync(DepartmentResponse department, CancellationToken cancellationToken)
    {
        var company = (await _unitOfWork.Companies.GetAsync(department.CompanyId, cancellationToken))!;

        while (true)
        {
            var number = await _unitOfWork.Departments.TakeNextEmployeeNumberAsync(department.DepartmentId, cancellationToken);
            var code = $"{company.Code}-{department.Code}-{number:D3}";

            // Almost always free. It is taken only when another department had the same code before, or somebody moved away with it, so we go on to the next number.
            if (!await _unitOfWork.Employees.CodeExistsAsync(code, cancellationToken))
                return code;
        }
    }
}
