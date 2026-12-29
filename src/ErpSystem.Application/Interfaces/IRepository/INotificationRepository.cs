using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Domain.Models.Collaboration;

namespace ErpSystem.Application.Interfaces.IRepository;

// Every method takes the user id, so a person can reach only their own messages.
public interface INotificationRepository
{
    Task<PagedResult<NotificationResponse>> GetPageAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken);

    // false = this person has no such message. Reading it twice keeps the first time.
    Task<bool> MarkReadAsync(long id, Guid userId, CancellationToken cancellationToken);
    Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken);

    // The message with one row for each person inside it.
    void Add(OutboxMessage message);
}
