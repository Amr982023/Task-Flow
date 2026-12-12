using TaskFlow.API.Common;
using TaskFlow.Domain.Exceptions;

namespace TaskFlow.API.Middleware;

/// <summary>
/// Global exception handling. Expected business failures never get here (services return a Result);
/// this catches the concurrency / duplicate conflicts raised by the Unit of Work and anything unexpected.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away: nothing to answer.
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted) throw;

            var result = ex switch
            {
                ConcurrencyException e => ProblemResults.Create(
                    context, StatusCodes.Status409Conflict, "Concurrency.Conflict", e.Message),

                DuplicateEntityException e => ProblemResults.Create(
                    context, StatusCodes.Status409Conflict, "Duplicate.Conflict", e.Message),

                DomainException e => ProblemResults.Create(
                    context, StatusCodes.Status400BadRequest, "Domain.Error", e.Message),

                _ => null
            };

            if (result is null)
            {
                _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
                result = ProblemResults.Create(
                    context, StatusCodes.Status500InternalServerError, "Server.Error",
                    "An unexpected error occurred. Please try again later.");
            }
            else
            {
                _logger.LogWarning(ex, "{Code} for {Method} {Path}", ex.GetType().Name, context.Request.Method, context.Request.Path);
            }

            context.Response.Clear();
            context.Response.StatusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(
                (Microsoft.AspNetCore.Mvc.ProblemDetails)result.Value!,
                options: null,
                contentType: "application/problem+json");
        }
    }
}
