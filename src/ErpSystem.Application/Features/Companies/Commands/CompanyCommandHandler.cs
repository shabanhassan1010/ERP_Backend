#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Companies.Commands;

public class CompanyCommandHandler :
    IRequestHandler<CreateCompanyCommand, CompanyResponse>,
    IRequestHandler<UpdateCompanyCommand, CompanyResponse>,
    IRequestHandler<SetCompanyActiveCommand, CompanyResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;

    public CompanyCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    #endregion

    #region Create
    public async Task<CompanyResponse> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = new Company();
        await FillAsync(company, request, cancellationToken);

        _unitOfWork.Companies.Add(company);
        return await SaveAsync(company, cancellationToken);
    }
    #endregion

    #region Update
    public async Task<CompanyResponse> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await FindAsync(request.Id, cancellationToken);
        await FillAsync(company, request, cancellationToken);

        return await SaveAsync(company, cancellationToken);
    }
    #endregion

    #region Activate and deactivate
    public async Task<CompanyResponse> Handle(SetCompanyActiveCommand request, CancellationToken cancellationToken)
    {
        var company = await FindAsync(request.Id, cancellationToken);

        if (request.IsActive)
            await CheckParentIsActiveAsync(company.ParentCompanyId, cancellationToken);
        else
            await CheckNothingUsesItAsync(company.CompanyId, cancellationToken);

        company.IsActive = request.IsActive;
        return await SaveAsync(company, cancellationToken);
    }
    #endregion

    #region Private Methods
    private async Task<Company> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Companies.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("This company does not exist.");
    }

    // Checks the fields, then copies them. CompanyId is 0 for a new company.
    private async Task FillAsync(Company company, CompanyFields fields, CancellationToken cancellationToken)
    {
        var code = fields.Code.ToUpperInvariant();   // alx and ALX are the same company
        if (await _unitOfWork.Companies.CodeExistsAsync(code, exceptId: company.CompanyId, cancellationToken))
            throw new ConflictException($"Another company has the code {code}.");

        // Only when the parent changes, so the name of an old company can still be corrected.
        if (fields.ParentCompanyId != company.ParentCompanyId)
        {
            await CheckParentIsActiveAsync(fields.ParentCompanyId, cancellationToken);
            await CheckNoLoopAsync(company.CompanyId, fields.ParentCompanyId, cancellationToken);
        }

        company.Code = code;
        company.NameEn = fields.NameEn.Trim();
        company.NameAr = fields.NameAr.TrimToNull();
        company.ParentCompanyId = fields.ParentCompanyId;
    }

    private async Task CheckParentIsActiveAsync(int? parentId, CancellationToken cancellationToken)
    {
        if (parentId is null)
            return;

        var parent = await _unitOfWork.Companies.FindAsync(parentId.Value, cancellationToken);
        if (parent is null || !parent.IsActive)
            throw new BusinessException("The parent company does not exist or is not active.");
    }

    // Example of a loop: ALX is under HO, and somebody puts HO under ALX. We climb from the new parent to the top, and must not meet the company itself.
    private async Task CheckNoLoopAsync(int companyId, int? newParentId, CancellationToken cancellationToken)
    {
        if (companyId == 0 || newParentId is null)
            return;   // nothing can be under a new company yet

        var parents = await _unitOfWork.Companies.GetParentsAsync(cancellationToken);
        var visited = new HashSet<int>();   // stops the climb if the data already has a loop
        for (var id = newParentId; id is not null && visited.Add(id.Value); id = parents.GetValueOrDefault(id.Value))
        {
            if (id == companyId)
                throw new BusinessException("A company can't be under itself, or under a company that is below it.");
        }
    }

    private async Task CheckNothingUsesItAsync(int companyId, CancellationToken cancellationToken)
    {
        var uses = await _unitOfWork.Companies.GetActiveUsesAsync(companyId, cancellationToken);

        var parts = new List<string>();
        if (uses.SubCompanies > 0) parts.Add($"companies under it: {uses.SubCompanies}");
        if (uses.Branches > 0) parts.Add($"branches: {uses.Branches}");
        if (uses.Departments > 0) parts.Add($"departments: {uses.Departments}");
        if (uses.Employees > 0) parts.Add($"employees: {uses.Employees}");

        if (parts.Count > 0)
            throw new BusinessException($"This company can't be deactivated. It still has active {string.Join(", ", parts)}.");
    }

    private async Task<CompanyResponse> SaveAsync(Company company, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await _unitOfWork.Companies.GetAsync(company.CompanyId, cancellationToken))!;   // read again, for the name of the parent
    }
    #endregion
}
