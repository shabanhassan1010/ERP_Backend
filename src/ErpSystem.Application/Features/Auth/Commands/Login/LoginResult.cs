using ErpSystem.Application.Features.Auth.DTOs;

namespace ErpSystem.Application.Features.Auth.Commands.Login;

// From the handler to the controller only. The controller sends Response as the body and puts RefreshToken in the cookie.
public record LoginResult(LoginResponse Response, RefreshTokenResult RefreshToken);
