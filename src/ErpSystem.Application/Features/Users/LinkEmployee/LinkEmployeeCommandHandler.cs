#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.LinkEmployee;

public class LinkEmployeeCommandHandler : IRequestHandler<LinkEmployeeCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly EmployeeLink _employeeLink;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<LinkEmployeeCommandHandler> _logger;
    #endregion

    #region Constructor
    public LinkEmployeeCommandHandler(IUnitOfWork unitOfWork, EmployeeLink employeeLink, ICurrentUser currentUser, ILogger<LinkEmployeeCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _employeeLink = employeeLink;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(LinkEmployeeCommand request, CancellationToken cancellationToken)
    {
        // 1. The login exists and has no employee yet, and the employee has no login yet.
        var user = await _unitOfWork.Users.FindByIdAsync(request.UserId)
            ?? throw new NotFoundException("This login does not exist.");
        if (await _unitOfWork.Users.GetEmployeeIdAsync(user.Id, cancellationToken) is not null)
            throw new BusinessException("This login already belongs to an employee.");
        await _employeeLink.CheckEmployeeIsFreeAsync(request.EmployeeId, cancellationToken);

        // 2. The link, and the role Employee next to the role they have. So Heba is HR and an employee.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _employeeLink.LinkAsync(request.EmployeeId, user.Id, cancellationToken);
            await _unitOfWork.Users.AddRoleAsync(user, AppRole.Employee);

            // The token that is open now does not know the employee. With a new stamp it stops, the screen refreshes, and the new token knows.
            // The refresh tokens stay, so the person does not sign in again.
            await _unitOfWork.Users.ChangeSecurityStampAsync(user.Id);
        }, cancellationToken);

        _logger.LogInformation("Login {UserId} was linked to employee {EmployeeId} by login {AdminId}.", user.Id, request.EmployeeId, _currentUser.UserId);
        return (await _unitOfWork.Users.GetAsync(user.Id, cancellationToken))!;
    }
}
