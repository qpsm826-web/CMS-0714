using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Middleware;

/// <summary>
/// Outermost middleware: catches any exception thrown further down the pipeline (a controller or
/// repository), logs it in full server-side, and returns ONE consistent 500 <see cref="ProblemDetails"/>
/// carrying only a generic, safe message — never the exception text, stack trace, SQL, or connection
/// details. Meaningful non-exception responses (401 unauthenticated, 403 forbidden, 400 validation)
/// are produced by other middleware and never reach this catch, so they pass through untouched.
/// </summary>
public class ExceptionHandlingMiddleware
{
    /// <summary>The only detail message returned to clients for an unhandled error.</summary>
    public const string GenericErrorMessage = "發生未預期的錯誤，請稍後再試。";

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // The full exception (message + stack trace) goes to the server log ONLY.
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
            {
                // The response is already on the wire; we cannot safely replace it.
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = GenericErrorMessage
            };

            // WriteAsJsonAsync writes application/json, which the Angular client parses into
            // HttpErrorResponse.error so the interceptor can read the safe message.
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
