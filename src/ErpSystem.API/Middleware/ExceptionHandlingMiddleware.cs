#region
using System.Text.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Domain.Exceptions;
using FluentValidation;
#endregion

namespace ErpSystem.API.Middleware;

// Handlers throw exceptions when they refuse. This one place turns them into a status and an ErrorResponse.
public class ExceptionHandlingMiddleware
{
    #region Fields
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    #endregion

    #region Constructor
    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    #endregion

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, "Some fields are not right.", GroupByField(exception));
        }
        catch (AuthenticationFailedException exception)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, exception.Message);
        }
        catch (ForbiddenException exception)
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, exception.Message);
        }
        catch (NotFoundException exception)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, exception.Message);
        }
        catch (ConflictException exception)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, exception.Message);
        }
        catch (ConcurrencyException exception)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, exception.Message, code: ErrorCodes.ChangedBySomebodyElse);
        }
        catch (BusinessException exception)
        {
            await WriteAsync(context, StatusCodes.Status422UnprocessableEntity, exception.Message);
        }
        catch (BadHttpRequestException exception)
        {
            // The server could not read the request, for example because it is too large (413). It is not a fault in our code.
            await WriteAsync(context, exception.StatusCode, "The request could not be read. It may be too large.");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The person closed the page. Nobody is waiting for an answer, and it is not an error.
        }
        catch (Exception exception)
        {
            // The details go to the log only. They can hold table names or paths that an outsider should not see.
            _logger.LogError(exception, "Unexpected error in {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "Something went wrong. Try again, and tell the system admin if it stays.");
        }
    }

    #region Private Methods
    private static async Task WriteAsync(HttpContext context, int status, string message, Dictionary<string, string[]>? errors = null, string? code = null)
    {
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = message, Code = code, Errors = errors });
    }

    private static Dictionary<string, string[]> GroupByField(ValidationException exception)
    {
        // Password becomes password, the name that the screen sent.
        return exception.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
    }
    #endregion
}
