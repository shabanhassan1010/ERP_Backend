#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

public class CreateHrAdminCommandHandler : IRequestHandler<CreateHrAdminCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateHrAdminCommandHandler> _logger;
    #endregion

    #region Constructor
    public CreateHrAdminCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<CreateHrAdminCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(CreateHrAdminCommand request, CancellationToken cancellationToken)
    {
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();

        // 1. Nobody else may have the same user name or the same email.
        if (await _unitOfWork.Users.FindByUserNameOrEmailAsync(request.UserName) is not null)
            throw new ConflictException("Somebody already has this user name.");
        if (email is not null && await _unitOfWork.Users.FindByUserNameOrEmailAsync(email) is not null)
            throw new ConflictException("Somebody already has this email.");

        // 2. The login and its role, together or nothing.
        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = email,
            MustChangePassword = true   // the admin knows this password, so it is only for the first sign-in
        };
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var failedRules = await _unitOfWork.Users.CreateAsync(user, request.Password, AppRole.HrAdmin);
            if (failedRules.Count > 0)
                throw new ValidationException(failedRules.Select(rule => new ValidationFailure(nameof(request.Password), rule)));
        }, cancellationToken);

        _logger.LogInformation("Login {UserId} with the role HrAdmin was created by login {AdminId}.", user.Id, _currentUser.UserId);
        return new UserResponse { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = [nameof(AppRole.HrAdmin)] };
    }
}
