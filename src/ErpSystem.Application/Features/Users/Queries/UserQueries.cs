#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Users.Queries;

// isActive=false gives the disabled logins. A login that is locked for 5 minutes is still an active one.
public class GetUsersQuery : PagedQuery, IRequest<PagedResult<UserResponse>>
{
}

public class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator() => Include(new PagedQueryValidator());
}

public record GetUserQuery(Guid Id) : IRequest<UserResponse>;

public class UserQueryHandler :
    IRequestHandler<GetUsersQuery, PagedResult<UserResponse>>,
    IRequestHandler<GetUserQuery, UserResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public UserQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<UserResponse>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetPageAsync(request, cancellationToken);
    }

    public async Task<UserResponse> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("This login does not exist.");
    }
}
