namespace ErpSystem.Application.Features.Auth.DTOs;

// What the server checks about a login at every request.
public record LoginState(string? SecurityStamp, bool MustChangePassword, bool IsDisabled);
