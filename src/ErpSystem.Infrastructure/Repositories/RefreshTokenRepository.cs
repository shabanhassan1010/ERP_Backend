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

    public async Task RevokeAllAsync(Guid userId)
    {
        await _context.RefreshTokens
            .Where(t => t.UserId == userId && !t.IsRevoked)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.IsRevoked, true));
    }
}
