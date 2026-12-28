using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);

    // Ends every open session of this login. Saves at once.
    Task RevokeAllAsync(Guid userId);
}
