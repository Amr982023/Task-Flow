using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Domain.Common;

namespace TaskFlow.API.Common;

/// <summary>Turns the Result returned by a service into an HTTP response. Controllers contain no other logic.</summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Handle(Result result)
        => result.IsSuccess ? NoContent() : ToProblem(result.Error);

    protected IActionResult Handle<T>(Result<T> result)
        => result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);

    protected IActionResult HandleCreated<T>(Result<T> result, Func<T, string> location)
        => result.IsSuccess ? Created(location(result.Value), result.Value) : ToProblem(result.Error);

    protected ObjectResult ToProblem(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return ProblemResults.Create(HttpContext, status, error);
    }
}
