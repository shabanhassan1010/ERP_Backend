using ErpSystem.Application.Interfaces.IRepository;

namespace ErpSystem.Application.Interfaces;

// All the repositories in one place, and one save for everything the handler changed.
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
