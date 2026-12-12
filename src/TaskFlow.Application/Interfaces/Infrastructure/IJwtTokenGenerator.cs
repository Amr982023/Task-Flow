using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Interfaces.Infrastructure;

public sealed record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenGenerator
{
    JwtTokenResult GenerateToken(User user);
}
