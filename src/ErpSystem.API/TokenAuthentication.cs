#region
using System.Security.Claims;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Interfaces;
using ErpSystem.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
#endregion

namespace ErpSystem.API;

// Reads the access token of every request. TokenService makes the token; this checks it.
public static class TokenAuthentication
{
    public const string MustChangePasswordClaim = "mustChangePassword";

    public static IServiceCollection AddTokenAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // The same settings that TokenService signs with.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwt) =>
            {
                options.MapInboundClaims = false;   // keep our short names: sub, role
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwt.Value.SigningKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    RoleClaimType = "role",                  // so [Authorize(Roles = ...)] finds the roles
                    ClockSkew = TimeSpan.FromSeconds(30)     // 5 minutes by default, too much for a token of 15 minutes
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = CheckLoginAsync,
                    OnChallenge = WriteUnauthorizedAsync,
                    OnForbidden = WriteForbiddenAsync
                };
            });

        // Every endpoint needs a token unless it says [AllowAnonymous]. So a forgotten [Authorize] closes a door instead of opening it.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    #region Private Methods
    // The signature is right. Now ask the database if this login is still as it was when the token was made.
    // This one small read is what makes a new password stop the other devices at once, not after 15 minutes.
    private static async Task CheckLoginAsync(TokenValidatedContext context)
    {
        var services = context.HttpContext.RequestServices;
        var principal = context.Principal!;

        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId))
        {
            context.Fail("The token has no user id.");
            return;
        }

        var login = await services.GetRequiredService<IUnitOfWork>().Users.GetLoginStateAsync(userId, context.HttpContext.RequestAborted);
        var stampInToken = principal.FindFirst("stamp")?.Value;
        if (login is null || !services.GetRequiredService<ITokenService>().IsCurrentStamp(stampInToken, login.SecurityStamp))
        {
            context.Fail("The login changed after this token was made.");
            return;
        }

        // The stamp stops the old tokens. This stops a token that was made at the very moment when the login was disabled.
        if (login.IsDisabled)
        {
            context.Fail("The login is disabled.");
            return;
        }

        if (login.MustChangePassword)
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(MustChangePasswordClaim, "true"));
    }

    // Without these two, ASP.NET answers with an empty body.
    private static async Task WriteUnauthorizedAsync(JwtBearerChallengeContext context)
    {
        context.HandleResponse();   // we write the answer ourselves
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = "Sign in first, or sign in again if your session has ended." });
    }

    private static async Task WriteForbiddenAsync(ForbiddenContext context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = "You don't have access to this." });
    }
    #endregion
}
