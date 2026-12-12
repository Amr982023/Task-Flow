using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Infrastructure;

namespace TaskFlow.Infrastructure.Security;

/// <summary>Passwords are never stored in clear text: only the BCrypt hash is saved.</summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private readonly int _workFactor;

    public PasswordHasher(IOptions<PasswordHasherSettings> settings)
    {
        _workFactor = settings.Value.WorkFactor;
    }

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, _workFactor);

    public bool Verify(string password, string passwordHash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false; // a malformed hash must never throw during login
        }
    }
}
