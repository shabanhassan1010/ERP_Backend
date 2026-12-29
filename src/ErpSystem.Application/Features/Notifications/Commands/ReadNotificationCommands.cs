#region
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Notifications.Commands;

public record ReadNotificationCommand(long Id) : IRequest;
public record ReadAllNotificationsCommand : IRequest;

public class ReadNotificationCommandHandler :
    IRequestHandler<ReadNotificationCommand>,
    IRequestHandler<ReadAllNotificationsCommand>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public ReadNotificationCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task Handle(ReadNotificationCommand request, CancellationToken cancellationToken)
    {
        // The same answer for "not yours" and "does not exist", so nobody learns about the messages of others.
        if (!await _unitOfWork.Notifications.MarkReadAsync(request.Id, _currentUser.UserId, cancellationToken))
            throw new NotFoundException("This notification does not exist.");
    }

    public async Task Handle(ReadAllNotificationsCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.Notifications.MarkAllReadAsync(_currentUser.UserId, cancellationToken);
    }
}
