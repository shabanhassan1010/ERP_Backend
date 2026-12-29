#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using FluentValidation;
using FluentValidation.Results;
#endregion

namespace ErpSystem.Application.Features.Users;

// Makes a login with one role. Two stories need the same steps: the login of HR, and the login of an employee.
public class LoginCreator
{
    private readonly IUnitOfWork _unitOfWork;

    public LoginCreator(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Call it inside a transaction: the login and its role are two saves.
    public async Task<ApplicationUser> CreateAsync(LoginFields fields, AppRole role)
    {
        var email = fields.Email.TrimToNull();

        // 1. Nobody else may have the same user name or the same email.
        if (await _unitOfWork.Users.FindByUserNameOrEmailAsync(fields.UserName) is not null)
            throw new ConflictException("Somebody already has this user name.");
        if (email is not null && await _unitOfWork.Users.FindByUserNameOrEmailAsync(email) is not null)
            throw new ConflictException("Somebody already has this email.");

        // 2. The login and its role.
        var user = new ApplicationUser
        {
            UserName = fields.UserName,
            Email = email,
            MustChangePassword = true   // the admin knows this password, so it is only for the first sign-in
        };
        var failedRules = await _unitOfWork.Users.CreateAsync(user, fields.Password, role);
        if (failedRules.Count > 0)
            throw new ValidationException(failedRules.Select(rule => new ValidationFailure(nameof(fields.Password), rule)));

        return user;
    }
}
