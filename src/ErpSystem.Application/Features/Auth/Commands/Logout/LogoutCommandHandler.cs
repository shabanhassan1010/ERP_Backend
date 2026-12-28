#region
using ErpSystem.Application.Interfaces;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Auth.Commands.Logout;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    #endregion

    #region Constructor
    public LogoutCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
    }
    #endregion

    // Never refuses. If the session has ended already, the person is signed out, and that is what they asked for.
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return;

        var current = await _unitOfWork.RefreshTokens.FindByHashAsync(_tokenService.HashRefreshToken(request.RefreshToken), cancellationToken);
        if (current is null)
            return;

        // The whole session, not only this token: another tab may have exchanged it a moment ago.
        await _unitOfWork.RefreshTokens.RevokeSessionAsync(current.UserId, current.SessionStartedAt);
    }
}
