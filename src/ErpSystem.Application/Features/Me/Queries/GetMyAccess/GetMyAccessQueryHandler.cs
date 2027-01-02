#region
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Me.Queries.GetMyAccess;

public class GetMyAccessQueryHandler : IRequestHandler<GetMyAccessQuery, MyAccessResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    #endregion

    #region Constructor
    public GetMyAccessQueryHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }
    #endregion

    public async Task<MyAccessResponse> Handle(GetMyAccessQuery request, CancellationToken cancellationToken)
    {
        // From the database, not from the token: the name is not in the token.
        var access = await _unitOfWork.Users.GetAccessAsync(_currentUser.UserId, cancellationToken)
            ?? throw new AuthenticationFailedException("Your session has ended. Sign in again.");

        var pages = PageList.For(access.Roles, access.Place?.PositionLevel, access.Place?.IsInATeam == true, access.Place?.HasWorkDomain == true);
        return new MyAccessResponse
        {
            UserName = access.UserName,
            DisplayName = access.EmployeeName ?? access.UserName,
            Roles = access.Roles,
            Pages = pages,
            HomePage = PageList.HomeOf(pages)
        };
    }
}
