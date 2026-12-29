using ErpSystem.Application.Features.Users.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Users.DisableUser;

// A login is never deleted, so the history of the person stays.
public record DisableUserCommand(Guid Id) : IRequest<UserResponse>;
public record EnableUserCommand(Guid Id) : IRequest<UserResponse>;
