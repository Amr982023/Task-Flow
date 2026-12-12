namespace TaskFlow.Application.Interfaces.Infrastructure;

/// <summary>The signed-in user of the current request. Implemented in the API layer from the JWT claims.</summary>
public interface ICurrentUserService
{
    int? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
}
