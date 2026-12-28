using MediatR;

namespace ErpSystem.Application.Features.Auth.Commands.Logout;

// RefreshToken comes from the cookie. null = the browser has no cookie.
public record LogoutCommand(string? RefreshToken) : IRequest;
