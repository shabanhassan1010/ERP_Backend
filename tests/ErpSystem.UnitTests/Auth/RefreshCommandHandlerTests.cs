#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.Commands.Refresh;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
#endregion

namespace ErpSystem.UnitTests.Auth;

public class RefreshCommandHandlerTests
{
    #region Setup
    private readonly Mock<IUnitOfWork> _unitOfWork = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<ISessionService> _sessionService = new();
    private readonly RefreshCommandHandler _handler;
    private readonly RefreshToken _token = new() { Id = 1, UserId = Guid.NewGuid(), TokenHash = "hash-1", ExpiresAt = DateTime.UtcNow.AddHours(1) };

    public RefreshCommandHandlerTests()
    {
        var tokenService = Mock.Of<ITokenService>(x => x.HashRefreshToken("token-1") == "hash-1");
        _handler = new RefreshCommandHandler(_unitOfWork.Object, tokenService, _sessionService.Object, TimeProvider.System, NullLogger<RefreshCommandHandler>.Instance);
        _unitOfWork.Setup(x => x.RefreshTokens.FindByHashAsync("hash-1", It.IsAny<CancellationToken>())).ReturnsAsync(_token);
    }

    private void TheTokenWasUsed(int secondsAgo)
    {
        _token.IsRevoked = true;
        _token.ReplacedByTokenHash = "hash-2";
        _unitOfWork.Setup(x => x.RefreshTokens.FindByHashAsync("hash-2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshToken { CreatedAt = DateTime.UtcNow.AddSeconds(-secondsAgo) });
    }

    private async Task AssertRefusedAsync(Times allSessionsEnded, string? token = "token-1")
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => _handler.Handle(new RefreshCommand(token), CancellationToken.None));
        _sessionService.Verify(x => x.EndAllAsync(_token.UserId), allSessionsEnded);
    }
    #endregion

    [Fact]
    public async Task Handle_Should_ContinueTheSession_When_TokenIsOpen()
    {
        var result = new LoginResult(new LoginResponse(), new RefreshTokenResult("token-2", "hash-2", DateTime.UtcNow));
        _sessionService.Setup(x => x.ContinueAsync(_token, It.IsAny<CancellationToken>())).ReturnsAsync(result);

        Assert.Same(result, await _handler.Handle(new RefreshCommand("token-1"), CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public async Task Handle_Should_Refuse_When_TokenIsMissingOrUnknown(string? token)
    {
        _unitOfWork.Setup(x => x.RefreshTokens.FindByHashAsync(It.IsNotIn("hash-1"), It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken?)null);

        await AssertRefusedAsync(Times.Never(), token);
    }

    [Fact]
    public async Task Handle_Should_OnlyRefuse_When_SessionTimeIsOver()
    {
        _token.ExpiresAt = DateTime.UtcNow.AddSeconds(-1);

        await AssertRefusedAsync(Times.Never());
    }

    [Fact]
    public async Task Handle_Should_OnlyRefuse_When_TheOtherTabUsedItNow()
    {
        TheTokenWasUsed(secondsAgo: 20);

        await AssertRefusedAsync(Times.Never());
    }

    [Fact]
    public async Task Handle_Should_EndAllSessions_When_AUsedTokenComesBackLater()
    {
        TheTokenWasUsed(secondsAgo: 40);

        await AssertRefusedAsync(Times.Once());
    }

    [Fact]
    public async Task Handle_Should_OnlyRefuse_When_ItWasEndedBySignOutOrNewPassword()
    {
        _token.IsRevoked = true;   // and no ReplacedByTokenHash

        await AssertRefusedAsync(Times.Never());
    }
}
