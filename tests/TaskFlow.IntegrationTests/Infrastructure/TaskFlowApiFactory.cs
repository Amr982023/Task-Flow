using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace TaskFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the real API against a real PostgreSQL running in a Docker container (Testcontainers).
/// Real database = the concurrency (xmin), unique-index and idempotency behaviour is what is really tested.
/// Docker must be running to execute these tests.
/// </summary>
public sealed class TaskFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@tests.local";
    public const string AdminPassword = "Admin@12345";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("taskflow_tests")
        .WithUsername("taskflow")
        .WithPassword("taskflow")
        .Build();

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _database.GetConnectionString(),
                ["ConnectionStrings:Redis"] = "",                 // in-memory cache
                ["Jwt:Secret"] = "integration-tests-secret-0123456789abcdef",
                ["Hangfire:Enabled"] = "false",                   // no background jobs in the tests
                ["PasswordHasher:WorkFactor"] = "4",              // fast hashing
                ["Seed:AdminEmail"] = AdminEmail,
                ["Seed:AdminPassword"] = AdminPassword,
                ["Storage:LocalPath"] = Path.Combine(Path.GetTempPath(), "taskflow-integration-tests")
            });
        });
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<TaskFlowApiFactory>
{
    public const string Name = "api";
}
