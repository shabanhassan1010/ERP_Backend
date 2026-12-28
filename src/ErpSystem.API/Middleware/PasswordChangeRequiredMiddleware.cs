#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
#endregion

namespace ErpSystem.API.Middleware;

// While the first password is not changed, the token opens only the endpoints marked [AllowBeforePasswordChange] (LG-03).
// It runs for every request, so a new endpoint is protected without a line in it.
public class PasswordChangeRequiredMiddleware
{
    private readonly RequestDelegate _next;

    public PasswordChangeRequiredMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // TokenAuthentication added this claim from the database a moment ago. It is not inside the token.
        var mustChange = context.User.HasClaim(TokenAuthentication.MustChangePasswordClaim, "true");

        var endpoint = context.GetEndpoint();
        var isOpen = endpoint?.Metadata.GetMetadata<AllowBeforePasswordChangeAttribute>() is not null
                  || endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null;   // such as sign-in

        if (!mustChange || isOpen)
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ErrorResponse
        {
            Message = "Change your password first.",
            Code = ErrorCodes.PasswordChangeRequired
        });
    }
}
