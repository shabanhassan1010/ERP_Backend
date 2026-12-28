namespace ErpSystem.Application.Features.Auth.DTOs;

// What the screen receives. The refresh token is not here on purpose: it goes in the cookie.
public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }

    // True = the screen opens the change password page only (LG-03).
    public bool MustChangePassword { get; set; }
}
