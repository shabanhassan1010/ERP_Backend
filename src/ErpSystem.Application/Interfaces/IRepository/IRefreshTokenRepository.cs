using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);
}
