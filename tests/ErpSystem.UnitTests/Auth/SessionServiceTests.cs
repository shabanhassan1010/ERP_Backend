#region
using ErpSystem.Application.Features.Auth;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Identity;
using Moq;
#endregion

namespace ErpSystem.UnitTests.Auth;

public class SessionServiceTests
{
    [Fact]
    public async Task Start_Should_ReturnTokensAndSaveOnlyTheHash()
    {
        // Arrange
        var unitOfWork = new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock };   // its repositories are mocks too
        var tokenService = new Mock<ITokenService>();
        var mona = new ApplicationUser { Id = Guid.NewGuid(), MustChangePassword = true };
        IList<string> roles = ["HrAdmin", "Employee"];
        unitOfWork.Setup(x => x.Users.GetRolesAsync(mona)).ReturnsAsync(roles);
        unitOfWork.Setup(x => x.Users.GetEmployeeIdAsync(mona.Id, It.IsAny<CancellationToken>())).ReturnsAsync(7);
        tokenService.Setup(x => x.CreateAccessToken(mona, 7, roles)).Returns(new AccessTokenResult("access", DateTime.UtcNow));
        tokenService.Setup(x => x.CreateRefreshToken(It.IsAny<DateTime>())).Returns(new RefreshTokenResult("refresh", "hash", DateTime.UtcNow));

        // Act
        var result = await new SessionService(unitOfWork.Object, tokenService.Object, TimeProvider.System).StartAsync(mona, CancellationToken.None);

        // Assert
        Assert.Equal("access", result.Response.AccessToken);
        Assert.True(result.Response.MustChangePassword);
        unitOfWork.Verify(x => x.RefreshTokens.Add(It.Is<RefreshToken>(t =>
            t.UserId == mona.Id && t.TokenHash == "hash" && t.SessionStartedAt != default)), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
