using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;

namespace ErpSystem.Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ErpSystemDbContext _context;

    public RefreshTokenRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    // Only marks the row as new. UnitOfWork.SaveChangesAsync writes it.
    public void Add(RefreshToken refreshToken)
    {
        _context.RefreshTokens.Add(refreshToken);
    }

    public async Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        return await _context.RefreshTokens
            .AsNoTracking()          // we only read it. Changes go through the UPDATEs below
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    // "Is it still open?" and "mark it as used" are one UPDATE. If two tabs send the same token together, only one of them gets 1 row.
    public async Task<bool> TryUseAsync(int id, string replacedByTokenHash)
    {
        var rows = await _context.RefreshTokens
            .Where(t => t.Id == id && !t.IsRevoked)
            .ExecuteUpdateAsync(update => update
                .SetProperty(t => t.IsRevoked, true)
                .SetProperty(t => t.ReplacedByTokenHash, replacedByTokenHash));
        return rows == 1;
    }

    // Every token of one session has the same SessionStartedAt, copied from the first one.
    public async Task RevokeSessionAsync(Guid userId, DateTime sessionStartedAt)
    {
        await _context.RefreshTokens
            .Where(t => t.UserId == userId && t.SessionStartedAt == sessionStartedAt && !t.IsRevoked)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.IsRevoked, true));
    }

    public async Task<int> DeleteOlderThanAsync(DateTime sessionStartedBefore, CancellationToken cancellationToken)
    {
        return await _context.RefreshTokens
            .Where(t => t.SessionStartedAt < sessionStartedBefore)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(Guid userId)
    {
        await _context.RefreshTokens
            .Where(t => t.UserId == userId && !t.IsRevoked)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.IsRevoked, true));
    }
}
