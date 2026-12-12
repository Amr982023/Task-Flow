using Microsoft.AspNetCore.Mvc;
using TaskFlow.Domain.Common;

namespace TaskFlow.API.Common;

internal static class ProblemResults
{
    public static ObjectResult Create(HttpContext context, int status, Error error)
        => Create(context, status, error.Code, error.Message);

    public static ObjectResult Create(HttpContext context, int status, string code, string message)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = code,
            Detail = message,
            Instance = context.Request.Path
        };

        // A stable code the frontend can switch on, independent of the message text.
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
