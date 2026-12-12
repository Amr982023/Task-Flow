using System.Security.Cryptography;
using System.Text;
using Hangfire.Dashboard;

namespace TaskFlow.Infrastructure.BackgroundJobs;

/// <summary>
/// The dashboard is opened from the browser, where the JWT (a header) is not sent,
/// so it is protected with basic auth. With no credentials configured it stays closed.
/// </summary>
public sealed class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    private readonly string _user;
    private readonly string _password;

    public HangfireDashboardAuthorizationFilter(string user, string password)
    {
        _user = user;
        _password = password;
    }

    public bool Authorize(DashboardContext context)
    {
        if (string.IsNullOrEmpty(_user) || string.IsNullOrEmpty(_password)) return false;

        var http = context.GetHttpContext();
        var header = http.Request.Headers.Authorization.ToString();

        if (header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header["Basic ".Length..]));
                var separator = decoded.IndexOf(':');

                if (separator > 0
                    && FixedTimeEquals(decoded[..separator], _user)
                    && FixedTimeEquals(decoded[(separator + 1)..], _password))
                    return true;
            }
            catch (FormatException)
            {
                // fall through to the challenge below
            }
        }

        http.Response.Headers["WWW-Authenticate"] = "Basic realm=\"TaskFlow Hangfire\"";
        return false;
    }

    private static bool FixedTimeEquals(string a, string b)
        => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
