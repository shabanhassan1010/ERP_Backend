#region
using ErpSystem.Application.Common.Models;
using Microsoft.AspNetCore.Diagnostics;
#endregion

namespace ErpSystem.API.Middleware;

// Some errors never reach our code, such as an address that does not exist. ASP.NET answers them with an empty body,
// and the screen would have nothing to show. This gives them a message. UseStatusCodePages calls it only when the body is empty.
public static class EmptyErrorResponse
{
    public static async Task WriteAsync(StatusCodeContext context)
    {
        var response = context.HttpContext.Response;

        var message = response.StatusCode switch
        {
            StatusCodes.Status404NotFound => "This address does not exist.",
            StatusCodes.Status405MethodNotAllowed => "This action is not available at this address.",
            StatusCodes.Status415UnsupportedMediaType => "The request must be JSON.",
            _ => "The request was refused. Try again, and tell the system admin if it stays."
        };

        await response.WriteAsJsonAsync(new ErrorResponse { Message = message });
    }
}
