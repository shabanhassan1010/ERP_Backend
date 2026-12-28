#region
using ErpSystem.Application.Features.Auth.Commands.ChangePassword;
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
#endregion

namespace ErpSystem.UnitTests.Auth;

public class ChangePasswordCommandHandlerTests
{
    #region Setup
    private readonly Mock<IUnitOfWork> _unitOfWork = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<ISessionService> _sessionService = new();
    private readonly ChangePasswordCommandHandler _handler;
    private readonly ApplicationUser _nada = new() { Id = Guid.NewGuid(), UserName = "nada", MustChangePassword = true };
    private readonly ChangePasswordCommand _command = new() { CurrentPassword = "Temp2026X", NewPassword = "Blue7River", ConfirmPassword = "Blue7River" };

    public ChangePasswordCommandHandlerTests()
    {
        var currentUser = Mock.Of<ICurrentUser>(x => x.UserId == _nada.Id);
        _handler = new ChangePasswordCommandHandler(_unitOfWork.Object, _sessionService.Object, currentUser, TimeProvider.System, NullLogger<ChangePasswordCommandHandler>.Instance);

        _unitOfWork.Setup(x => x.Users.FindByIdAsync(_nada.Id)).ReturnsAsync(_nada);
        _unitOfWork.Setup(x => x.Users.CheckPasswordAsync(_nada, "Temp2026X")).ReturnsAsync(true);
        _unitOfWork.Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<Task> work, CancellationToken _) => work());   // the mock has no database, so it only runs the work
    }

    private void TheNewPasswordFails(params string[] rules)
    {
        _unitOfWork.Setup(x => x.Users.ChangePasswordAsync(_nada, _command.CurrentPassword, _command.NewPassword)).ReturnsAsync(rules);
    }

    private void VerifyOldSessionsEnded(Times times)
    {
        _unitOfWork.Verify(x => x.RefreshTokens.RevokeAllAsync(_nada.Id), times);
    }
    #endregion

    [Fact]
    public async Task Handle_Should_EndOldSessionsAndStartANewOne_When_AllIsRight()
    {
        TheNewPasswordFails();   // no rule
        var session = new LoginResult(new LoginResponse(), new RefreshTokenResult("refresh", "hash", DateTime.UtcNow));
        _sessionService.Setup(x => x.StartAsync(_nada, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var result = await _handler.Handle(_command, CancellationToken.None);

        Assert.Same(session, result);
        VerifyOldSessionsEnded(Times.Once());
    }

    [Fact]
    public async Task Handle_Should_NameTheField_When_NewPasswordFailsARule()
    {
        TheNewPasswordFails("Too common.");

        var exception = await Assert.ThrowsAsync<ValidationException>(() => _handler.Handle(_command, CancellationToken.None));

        Assert.Equal("NewPassword", Assert.Single(exception.Errors).PropertyName);
        VerifyOldSessionsEnded(Times.Never());
    }

    [Fact]
    public async Task Handle_Should_KeepTheSession_When_CurrentPasswordIsWrong()
    {
        _command.CurrentPassword = "Wrong1234";

        await Assert.ThrowsAsync<BusinessException>(() => _handler.Handle(_command, CancellationToken.None));

        _unitOfWork.Verify(x => x.Users.RecordWrongPasswordAsync(_nada.Id), Times.Once);
        VerifyOldSessionsEnded(Times.Never());
    }

    [Fact]
    public async Task Handle_Should_SignOutEverywhere_When_ThisWrongTryLocksTheLogin()
    {
        _command.CurrentPassword = "Wrong1234";
        _unitOfWork.Setup(x => x.Users.RecordWrongPasswordAsync(_nada.Id)).ReturnsAsync(true);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => _handler.Handle(_command, CancellationToken.None));

        _unitOfWork.Verify(x => x.Users.ChangeSecurityStampAsync(_nada.Id), Times.Once);
        VerifyOldSessionsEnded(Times.Once());
    }

    [Fact]
    public async Task Handle_Should_NotEvenCheckThePassword_When_LoginIsLocked()
    {
        _nada.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(1);

        await Assert.ThrowsAsync<BusinessException>(() => _handler.Handle(_command, CancellationToken.None));

        _unitOfWork.Verify(x => x.Users.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("", "Blue7River", "Blue7River", "CurrentPassword")]
    [InlineData("Temp2026X", "", "", "NewPassword")]
    [InlineData("Temp2026X", "Temp2026X", "Temp2026X", "NewPassword")]      // the same as the current one
    [InlineData("Temp2026X", "Blue7River", "Blue7Riverr", "ConfirmPassword")]
    public void Validate_Should_NameTheWrongField(string current, string newPassword, string confirm, string field)
    {
        var result = new ChangePasswordCommandValidator().Validate(
            new ChangePasswordCommand { CurrentPassword = current, NewPassword = newPassword, ConfirmPassword = confirm });

        Assert.Equal(field, Assert.Single(result.Errors).PropertyName);
    }
}
