#region
using System.Threading.RateLimiting;
using ErpSystem.API.Services;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
#endregion

namespace ErpSystem.API;

public static class ModuleApiDependencies
{
    public const string LoginRateLimit = "login";

    public static IServiceCollection AddApiDependencies(this IServiceCollection services)
    {
        #region Controllers
        services.AddControllers(options =>
            {
                // Without this, a missing field is refused by ASP.NET with its own words. We want the words of our validators.
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                // ASP.NET has its own shape for errors (ProblemDetails). The screen reads only ours, so EmptyErrorResponse writes them.
                options.SuppressMapClientErrors = true;

                // Wrong JSON, or a word where a number must be, never reaches the validators. Give it the same shape as our other errors.
                options.InvalidModelStateResponseFactory = _ =>
                    new BadRequestObjectResult(new ErrorResponse { Message = "The request could not be read. Check the JSON, and the values in the address." });
            });
        #endregion

        #region Who is signed in
        services.AddTokenAuthentication();
        services.AddHttpContextAccessor();   // lets CurrentUser read the request
        services.AddScoped<ICurrentUser, CurrentUser>();
        #endregion

        #region Work in the background
        services.AddHostedService<RefreshTokenCleanupService>();
        #endregion

        #region Rate limiting
        // Stops somebody from trying one password on all the employees. The lock of 5 wrong tries can't see that, because it counts per login.
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",   // each address has its own count
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 40,   // an office shares one address, so not too small
                    Window = TimeSpan.FromMinutes(1)
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ErrorResponse { Message = "Too many tries. Wait a minute, then try again." }, cancellationToken);
            };
        });
        #endregion

        return services;
    }
}
