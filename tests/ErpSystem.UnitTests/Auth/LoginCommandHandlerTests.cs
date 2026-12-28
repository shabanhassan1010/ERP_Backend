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
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly LoginCommandHandler _handler;
    private readonly ApplicationUser _mona = new() { Id = Guid.NewGuid(), UserName = "mona", MustChangePassword = true };
    private readonly LoginCommand _command = new() { UserNameOrEmail = " mona ", Password = "Blue7River" };

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(_unitOfWork.Object, _tokenService.Object, TimeProvider.System, NullLogger<LoginCommandHandler>.Instance);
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
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);   // no session was made
    }
    #endregion

    [Fact]
    public async Task Handle_Should_ReturnTokensAndSaveOnlyTheHash_When_PasswordIsCorrect()
    {
        MonaExists(passwordIsCorrect: true);
        _mona.AccessFailedCount = 3;
        IList<string> roles = ["HrAdmin", "Employee"];
        _unitOfWork.Setup(x => x.Users.GetRolesAsync(_mona)).ReturnsAsync(roles);
        _unitOfWork.Setup(x => x.Users.GetEmployeeIdAsync(_mona.Id, It.IsAny<CancellationToken>())).ReturnsAsync(7);
        _tokenService.Setup(x => x.CreateAccessToken(_mona, 7, roles)).Returns(new AccessTokenResult("access", DateTime.UtcNow));
        _tokenService.Setup(x => x.CreateRefreshToken(It.IsAny<DateTime>())).Returns(new RefreshTokenResult("refresh", "hash", DateTime.UtcNow));

        var result = await _handler.Handle(_command, CancellationToken.None);

        Assert.Equal("access", result.Response.AccessToken);
        Assert.True(result.Response.MustChangePassword);
        _unitOfWork.Verify(x => x.Users.ClearWrongPasswordsAsync(_mona.Id), Times.Once);
        _unitOfWork.Verify(x => x.RefreshTokens.Add(It.Is<RefreshToken>(t =>
            t.UserId == _mona.Id && t.TokenHash == "hash" && t.SessionStartedAt != default)), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
