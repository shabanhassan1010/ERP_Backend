#region
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly LoginCreator _loginCreator;
    private readonly EmployeeLink _employeeLink;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateUserCommandHandler> _logger;
    #endregion

    #region Constructor
    public CreateUserCommandHandler(IUnitOfWork unitOfWork, LoginCreator loginCreator, EmployeeLink employeeLink, Notifier notifier,
                                    ICurrentUser currentUser, ILogger<CreateUserCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _loginCreator = loginCreator;
        _employeeLink = employeeLink;
        _notifier = notifier;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeLink.CheckEmployeeIsFreeAsync(request.EmployeeId, cancellationToken);

        // The login, its role, the link to the employee and the welcome message: together or nothing. So no login is ever left without its employee.
        var userId = Guid.Empty;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            userId = (await _loginCreator.CreateAsync(request, AppRole.Employee)).Id;
            await _employeeLink.LinkAsync(request.EmployeeId, userId, cancellationToken);
            await _notifier.LoginCreatedAsync(userId, employee.NameEn, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Login {UserId} for employee {EmployeeId} was created by login {AdminId}.", userId, request.EmployeeId, _currentUser.UserId);
        return (await _unitOfWork.Users.GetAsync(userId, cancellationToken))!;
    }
}
