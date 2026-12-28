using ErpSystem.Application.Interfaces;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Infrastructure.DBContext;

namespace ErpSystem.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ErpSystemDbContext _context;

    public IUserRepository Users { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    public UnitOfWork(ErpSystemDbContext context, IUserRepository users, IRefreshTokenRepository refreshTokens)
    {
        _context = context;
        Users = users;
        RefreshTokens = refreshTokens;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
