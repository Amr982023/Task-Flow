using TaskFlow.Application.Interfaces.Infrastructure;

namespace TaskFlow.API.Services;

/// <summary>Reads the signed-in user from the validated JWT of the current request.</summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public int? UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated => _accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public bool IsAdmin => _accessor.HttpContext?.User.IsInRole("Admin") == true;
}
