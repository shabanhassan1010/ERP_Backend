#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
#endregion

namespace ErpSystem.UnitTests.Auth;

public class LoginCommandHandlerTests
{
    #region Setup
    private readonly Mock<IUnitOfWork> _unitOfWork = new() { DefaultValue = DefaultValue.Mock };   // its repositories are mocks too
    private readonly Mock<ISessionService> _sessionService = new();
    private readonly LoginCommandHandler _handler;
    private readonly ApplicationUser _mona = new() { Id = Guid.NewGuid(), UserName = "mona" };
    private readonly LoginCommand _command = new() { UserNameOrEmail = " mona ", Password = "Blue7River" };

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(_unitOfWork.Object, _sessionService.Object, TimeProvider.System, NullLogger<LoginCommandHandler>.Instance);
    }

    private void MonaExists(bool passwordIsCorrect)
    {
        _unitOfWork.Setup(x => x.Users.FindByUserNameOrEmailAsync("mona")).ReturnsAsync(_mona);
        _unitOfWork.Setup(x => x.Users.CheckPasswordAsync(_mona, _command.Password)).ReturnsAsync(passwordIsCorrect);
    }

    private async Task AssertRefusedAsync()
    {
        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() => _handler.Handle(_command, CancellationToken.None));
        Assert.Equal(LoginCommandHandler.RefusedMessage, exception.Message);
        _sessionService.Verify(x => x.StartAsync(It.IsAny<ApplicationUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    #endregion

    [Fact]
    public async Task Handle_Should_ClearTheCountAndStartASession_When_PasswordIsCorrect()
    {
        MonaExists(passwordIsCorrect: true);
        _mona.AccessFailedCount = 3;
        var session = new LoginResult(new LoginResponse(), new RefreshTokenResult("refresh", "hash", DateTime.UtcNow));
        _sessionService.Setup(x => x.StartAsync(_mona, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var result = await _handler.Handle(_command, CancellationToken.None);

        Assert.Same(session, result);
        _unitOfWork.Verify(x => x.Users.ClearWrongPasswordsAsync(_mona.Id), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_RefuseAndCountTheTry_When_PasswordIsWrong()
    {
        MonaExists(passwordIsCorrect: false);

        await AssertRefusedAsync();

        _unitOfWork.Verify(x => x.Users.RecordWrongPasswordAsync(_mona.Id), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_RefuseWithTheSameMessage_When_LoginDoesNotExist()
    {
        _unitOfWork.Setup(x => x.Users.FindByUserNameOrEmailAsync("mona")).ReturnsAsync((ApplicationUser?)null);

        await AssertRefusedAsync();

        _unitOfWork.Verify(x => x.Users.CheckPasswordAsync(null, _command.Password), Times.Once);   // the same time is spent
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_Should_RefuseWithoutCounting_When_LoginIsLockedOrDisabled(bool passwordIsCorrect)
    {
        MonaExists(passwordIsCorrect);
        _mona.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(1);

        await AssertRefusedAsync();

        _unitOfWork.Verify(x => x.Users.RecordWrongPasswordAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Theory]
    [InlineData("", "Blue7River")]
    [InlineData("mona", "")]
    [InlineData("   ", "Blue7River")]
    public void Validate_Should_Refuse_When_AFieldIsEmpty(string userNameOrEmail, string password)
    {
        var result = new LoginCommandValidator().Validate(new LoginCommand { UserNameOrEmail = userNameOrEmail, Password = password });

        Assert.Single(result.Errors);
    }
}
