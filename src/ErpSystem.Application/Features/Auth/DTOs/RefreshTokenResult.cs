namespace ErpSystem.Application.Features.Auth.DTOs;

// Token goes to the browser. TokenHash goes to the database.
public record RefreshTokenResult(string Token, string TokenHash, DateTime ExpiresAt);
