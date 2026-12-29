#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Application.Interfaces;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Notifications.Queries;

// My messages, the newest first. There is no user id here: "me" comes from the token.
public class GetMyNotificationsQuery : PageRequest, IRequest<PagedResult<NotificationResponse>>
{
    public bool UnreadOnly { get; set; }
}

public class GetMyNotificationsQueryValidator : AbstractValidator<GetMyNotificationsQuery>
{
    public GetMyNotificationsQueryValidator() => Include(new PageRequestValidator());
}

// The number on the bell. The screen asks for it again and again, so it is one small count and not the list.
public record GetMyUnreadCountQuery : IRequest<int>;

public class NotificationQueryHandler :
    IRequestHandler<GetMyNotificationsQuery, PagedResult<NotificationResponse>>,
    IRequestHandler<GetMyUnreadCountQuery, int>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public NotificationQueryHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<NotificationResponse>> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Notifications.GetPageAsync(_currentUser.UserId, request.UnreadOnly, request, cancellationToken);
    }

    public async Task<int> Handle(GetMyUnreadCountQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Notifications.CountUnreadAsync(_currentUser.UserId, cancellationToken);
    }
}
