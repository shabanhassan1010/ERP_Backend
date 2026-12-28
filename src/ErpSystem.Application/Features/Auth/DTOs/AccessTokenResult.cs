namespace ErpSystem.Application.Features.Auth.DTOs;

// A record, because it only carries two values from the token service to the handler and never changes.
public record AccessTokenResult(string Token, DateTime ExpiresAt);
