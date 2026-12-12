using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using TaskFlow.API.Common;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Filters;

/// <summary>
/// Makes a POST safe to retry. The client sends an "Idempotency-Key" header (any unique string, e.g. a GUID):
///  - first time the key is seen  -> the action runs and its response is stored;
///  - same key again, same request -> the stored response is returned and the action does NOT run again;
///  - same key, different request -> 422;  same key still running -> 409.
/// Without the header the action runs normally. Only successful (2xx) responses are stored;
/// a failed request releases the key so the client can fix it and retry.
/// </summary>
public sealed class IdempotencyFilter : IAsyncActionFilter
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayedHeaderName = "Idempotency-Replayed";

    private readonly IIdempotencyService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly JsonSerializerOptions _json;

    public IdempotencyFilter(
        IIdempotencyService service,
        ICurrentUserService currentUser,
        IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> jsonOptions)
    {
        _service = service;
        _currentUser = currentUser;
        _json = jsonOptions.Value.JsonSerializerOptions;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var key = http.Request.Headers[HeaderName].ToString().Trim();

        if (string.IsNullOrEmpty(key) || _currentUser.UserId is not { } userId)
        {
            await next();
            return;
        }

        if (key.Length > 100)
        {
            context.Result = ProblemResults.Create(
                http, StatusCodes.Status400BadRequest, "Idempotency.KeyTooLong", "The Idempotency-Key must not exceed 100 characters.");
            return;
        }

        var requestHash = ComputeRequestHash(context);
        var begin = await _service.BeginAsync(userId, key, requestHash, http.RequestAborted);

        switch (begin.Outcome)
        {
            case IdempotencyOutcome.Replay:
                http.Response.Headers[ReplayedHeaderName] = "true";
                context.Result = new ContentResult
                {
                    StatusCode = begin.StatusCode,
                    Content = begin.Body,
                    ContentType = "application/json"
                };
                return;

            case IdempotencyOutcome.InProgress:
                context.Result = ProblemResults.Create(
                    http, StatusCodes.Status409Conflict, "Idempotency.InProgress",
                    "A request with this Idempotency-Key is still being processed.");
                return;

            case IdempotencyOutcome.RequestMismatch:
                context.Result = ProblemResults.Create(
                    http, StatusCodes.Status422UnprocessableEntity, "Idempotency.Mismatch",
                    "This Idempotency-Key was already used with a different request.");
                return;
        }

        // Proceed: run the action, then store the response (or release the key if it failed).
        ActionExecutedContext executed;
        try
        {
            executed = await next();
        }
        catch
        {
            await _service.ReleaseAsync(userId, key, CancellationToken.None);
            throw;
        }

        if (executed.Exception is not null && !executed.ExceptionHandled)
        {
            await _service.ReleaseAsync(userId, key, CancellationToken.None);
            return;
        }

        var (statusCode, body) = Describe(executed.Result);

        if (statusCode is >= 200 and < 300)
            await _service.CompleteAsync(userId, key, statusCode, body, CancellationToken.None);
        else
            await _service.ReleaseAsync(userId, key, CancellationToken.None);
    }

    private (int StatusCode, string? Body) Describe(IActionResult? result) => result switch
    {
        ObjectResult objectResult => (
            objectResult.StatusCode ?? StatusCodes.Status200OK,
            objectResult.Value is null ? null : JsonSerializer.Serialize(objectResult.Value, _json)),

        StatusCodeResult statusResult => (statusResult.StatusCode, null),

        _ => (StatusCodes.Status500InternalServerError, null)
    };

    /// <summary>Hash of "what the client asked": method, route and the bound arguments (the body).</summary>
    private string ComputeRequestHash(ActionExecutingContext context)
    {
        var request = context.HttpContext.Request;

        var arguments = context.ActionArguments
            .Where(a => a.Value is not CancellationToken)
            .OrderBy(a => a.Key, StringComparer.Ordinal)
            .ToDictionary(a => a.Key, a => a.Value);

        var text = $"{request.Method}|{request.Path}{request.QueryString}|{JsonSerializer.Serialize(arguments, _json)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
}

/// <summary>Put it on a POST action to make it idempotent.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IdempotentAttribute : ServiceFilterAttribute
{
    public IdempotentAttribute() : base(typeof(IdempotencyFilter))
    {
    }
}
