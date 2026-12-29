#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Departments.Commands;

public class DepartmentCommandHandler :
    IRequestHandler<CreateDepartmentCommand, DepartmentResponse>,
    IRequestHandler<UpdateDepartmentCommand, DepartmentResponse>,
    IRequestHandler<SetDepartmentActiveCommand, DepartmentResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;

    public DepartmentCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    #endregion

    #region Create
    public async Task<DepartmentResponse> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        await CheckCompanyIsActiveAsync(request.CompanyId, cancellationToken);

        var department = new Department { CompanyId = request.CompanyId };
        await FillAsync(department, request, cancellationToken);

        _unitOfWork.Departments.Add(department);
        return await SaveAsync(department, cancellationToken);
    }
    #endregion

    #region Update
    public async Task<DepartmentResponse> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await FindAsync(request.Id, cancellationToken);
        await FillAsync(department, request, cancellationToken);

        return await SaveAsync(department, cancellationToken);
    }
    #endregion

    #region Activate and deactivate
    public async Task<DepartmentResponse> Handle(SetDepartmentActiveCommand request, CancellationToken cancellationToken)
    {
        var department = await FindAsync(request.Id, cancellationToken);

        if (request.IsActive)
        {
            await CheckCompanyIsActiveAsync(department.CompanyId, cancellationToken);
            await CheckBranchAsync(department.BranchId, department.CompanyId, cancellationToken);
        }
        else
        {
            await CheckNothingUsesItAsync(department.DepartmentId, cancellationToken);
        }

        department.IsActive = request.IsActive;
        return await SaveAsync(department, cancellationToken);
    }
    #endregion

    #region Private Methods
    private async Task<Department> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Departments.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("This department does not exist.");
    }

    // Checks the fields, then copies them. DepartmentId is 0 for a new department.
    private async Task FillAsync(Department department, DepartmentFields fields, CancellationToken cancellationToken)
    {
        var code = fields.Code.ToUpperInvariant();   // it and IT are the same department
        if (await _unitOfWork.Departments.CodeExistsAsync(department.CompanyId, code, exceptId: department.DepartmentId, cancellationToken))
            throw new ConflictException($"This company already has a department with the code {code}.");

        // Only when the branch changes, so the name of an old department can still be corrected.
        if (fields.BranchId != department.BranchId)
            await CheckBranchAsync(fields.BranchId, department.CompanyId, cancellationToken);

        department.Code = code;
        department.NameEn = fields.NameEn.Trim();
        department.NameAr = fields.NameAr.TrimToNull();
        department.BranchId = fields.BranchId;
    }

    private async Task CheckCompanyIsActiveAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _unitOfWork.Companies.FindAsync(companyId, cancellationToken);
        if (company is null || !company.IsActive)
            throw new BusinessException("The company does not exist or is not active.");
    }

    // The database only knows that the branch exists. That it is in the same company is checked here.
    private async Task CheckBranchAsync(int? branchId, int companyId, CancellationToken cancellationToken)
    {
        if (branchId is null)
            return;

        var branch = await _unitOfWork.Branches.FindAsync(branchId.Value, cancellationToken);
        if (branch is null || !branch.IsActive || branch.CompanyId != companyId)
            throw new BusinessException("The branch must be an active branch of the same company.");
    }

    private async Task CheckNothingUsesItAsync(int departmentId, CancellationToken cancellationToken)
    {
        var uses = await _unitOfWork.Departments.GetActiveUsesAsync(departmentId, cancellationToken);

        var parts = new List<string>();
        if (uses.Employees > 0) parts.Add($"employees: {uses.Employees}");
        if (uses.Teams > 0) parts.Add($"teams: {uses.Teams}");
        if (uses.WorkDomains > 0) parts.Add($"work domains: {uses.WorkDomains}");

        if (parts.Count > 0)
            throw new BusinessException($"This department can't be deactivated. It still has active {string.Join(", ", parts)}.");
    }

    private async Task<DepartmentResponse> SaveAsync(Department department, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await _unitOfWork.Departments.GetAsync(department.DepartmentId, cancellationToken))!;   // read again, for the names of the company and the branch
    }
    #endregion
}
