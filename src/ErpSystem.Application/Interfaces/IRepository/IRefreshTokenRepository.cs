using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);

    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    // Marks a token as used. False = another request used it a moment before us.
    Task<bool> TryUseAsync(int id, string replacedByTokenHash);

    // Sign out on one device: ends one session, the others go on. Saves at once.
    Task RevokeSessionAsync(Guid userId, DateTime sessionStartedAt);

    // Ends every open session of this login. Saves at once.
    Task RevokeAllAsync(Guid userId);

    // The daily cleanup. Returns how many rows were deleted.
    Task<int> DeleteOlderThanAsync(DateTime sessionStartedBefore, CancellationToken cancellationToken);
}
