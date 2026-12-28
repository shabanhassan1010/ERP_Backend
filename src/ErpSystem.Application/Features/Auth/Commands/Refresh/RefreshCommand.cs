using ErpSystem.Application.Features.Auth.Commands.Login;
using MediatR;

namespace ErpSystem.Application.Features.Auth.Commands.Refresh;

// RefreshToken comes from the cookie. null = the browser has no cookie.
public record RefreshCommand(string? RefreshToken) : IRequest<LoginResult>;
