#region
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Interfaces;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Me.Queries.GetMyProfile;

public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, MyProfileResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public GetMyProfileQueryHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }
    #endregion

    public async Task<MyProfileResponse> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        // From the database, not from the token, so a promotion shows at once.
        return new MyProfileResponse
        {
            PositionLevel = await _unitOfWork.Employees.GetPositionOfLoginAsync(_currentUser.UserId, cancellationToken)
        };
    }
}
