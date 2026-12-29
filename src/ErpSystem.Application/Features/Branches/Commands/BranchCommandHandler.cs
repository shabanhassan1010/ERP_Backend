#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Branches.Commands;

public class BranchCommandHandler :
    IRequestHandler<CreateBranchCommand, BranchResponse>,
    IRequestHandler<UpdateBranchCommand, BranchResponse>,
    IRequestHandler<SetBranchActiveCommand, BranchResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;

    public BranchCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    #endregion

    #region Create
    public async Task<BranchResponse> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        await CheckCompanyIsActiveAsync(request.CompanyId, cancellationToken);

        var branch = new Branch { CompanyId = request.CompanyId };
        await FillAsync(branch, request, cancellationToken);

        _unitOfWork.Branches.Add(branch);
        return await SaveAsync(branch, cancellationToken);
    }
    #endregion

    #region Update
    public async Task<BranchResponse> Handle(UpdateBranchCommand request, CancellationToken cancellationToken)
    {
        var branch = await FindAsync(request.Id, cancellationToken);
        await FillAsync(branch, request, cancellationToken);

        return await SaveAsync(branch, cancellationToken);
    }
    #endregion

    #region Activate and deactivate
    public async Task<BranchResponse> Handle(SetBranchActiveCommand request, CancellationToken cancellationToken)
    {
        var branch = await FindAsync(request.Id, cancellationToken);

        if (request.IsActive)
        {
            await CheckCompanyIsActiveAsync(branch.CompanyId, cancellationToken);
        }
        else
        {
            var departments = await _unitOfWork.Branches.CountActiveDepartmentsAsync(branch.BranchId, cancellationToken);
            if (departments > 0)
                throw new BusinessException($"This branch can't be deactivated. It still has active departments: {departments}.");
        }

        branch.IsActive = request.IsActive;
        return await SaveAsync(branch, cancellationToken);
    }
    #endregion

    #region Private Methods
    private async Task<Branch> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Branches.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("This branch does not exist.");
    }

    private async Task CheckCompanyIsActiveAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _unitOfWork.Companies.FindAsync(companyId, cancellationToken);
        if (company is null || !company.IsActive)
            throw new BusinessException("The company does not exist or is not active.");
    }

    // Checks the fields, then copies them. BranchId is 0 for a new branch.
    private async Task FillAsync(Branch branch, BranchFields fields, CancellationToken cancellationToken)
    {
        var name = fields.NameEn.Trim();
        if (await _unitOfWork.Branches.NameExistsAsync(branch.CompanyId, name, exceptId: branch.BranchId, cancellationToken))
            throw new ConflictException($"This company already has a branch with the name {name}.");

        branch.NameEn = name;
        branch.NameAr = fields.NameAr.TrimToNull();
    }

    private async Task<BranchResponse> SaveAsync(Branch branch, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await _unitOfWork.Branches.GetAsync(branch.BranchId, cancellationToken))!;   // read again, for the name of the company
    }
    #endregion
}
