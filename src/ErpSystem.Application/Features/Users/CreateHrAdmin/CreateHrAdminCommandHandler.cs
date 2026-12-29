#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

public class CreateHrAdminCommandHandler : IRequestHandler<CreateHrAdminCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly LoginCreator _loginCreator;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateHrAdminCommandHandler> _logger;
    #endregion

    #region Constructor
    public CreateHrAdminCommandHandler(IUnitOfWork unitOfWork, LoginCreator loginCreator, ICurrentUser currentUser, ILogger<CreateHrAdminCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _loginCreator = loginCreator;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(CreateHrAdminCommand request, CancellationToken cancellationToken)
    {
        var userId = Guid.Empty;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            userId = (await _loginCreator.CreateAsync(request, AppRole.HrAdmin)).Id;
        }, cancellationToken);

        _logger.LogInformation("Login {UserId} with the role HrAdmin was created by login {AdminId}.", userId, _currentUser.UserId);
        return (await _unitOfWork.Users.GetAsync(userId, cancellationToken))!;
    }
}
