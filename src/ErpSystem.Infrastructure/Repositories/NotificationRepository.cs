#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Models.Collaboration;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly ErpSystemDbContext _context;
    private readonly TimeProvider _timeProvider;

    public NotificationRepository(ErpSystemDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    #region To show
    public async Task<PagedResult<NotificationResponse>> GetPageAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = _context.UserNotifications.Where(n => n.UserId == userId);
        if (unreadOnly)
            rows = rows.Where(n => n.ReadAt == null);

        return await rows
            .OrderByDescending(n => n.UserNotificationId)   // the id only goes up, so this is the newest first
            .Select(n => new NotificationResponse
            {
                Id = n.UserNotificationId,
                Type = n.OutboxMessage.MessageType,
                Title = n.Title,
                Body = n.Body,
                PageKey = n.PageKey,
                RecordId = n.RecordId,
                CreatedAt = n.CreatedAt,
                ReadAt = n.ReadAt
            })
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.UserNotifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, cancellationToken);
    }
    #endregion

    #region To change
    public async Task<bool> MarkReadAsync(long id, Guid userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var changed = await _context.UserNotifications
            .Where(n => n.UserNotificationId == id && n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(n => n.ReadAt, now), cancellationToken);

        // Nothing changed: it was read before, which is fine, or it is not theirs.
        return changed > 0 || await _context.UserNotifications.AnyAsync(n => n.UserNotificationId == id && n.UserId == userId, cancellationToken);
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await _context.UserNotifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(n => n.ReadAt, now), cancellationToken);
    }

    public void Add(OutboxMessage message)
    {
        _context.OutboxMessages.Add(message);
    }
    #endregion
}
