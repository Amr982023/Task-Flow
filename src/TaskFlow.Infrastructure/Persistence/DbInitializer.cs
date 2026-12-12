using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var context = provider.GetRequiredService<AppDbContext>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        // With migrations (dotnet ef migrations add ...) the database is migrated;
        // before the first migration exists (and in tests) the schema is created from the model.
        if (context.Database.GetMigrations().Any())
            await context.Database.MigrateAsync(cancellationToken);
        else
            await context.Database.EnsureCreatedAsync(cancellationToken);

        var seed = provider.GetRequiredService<IOptions<SeedSettings>>().Value;
        if (string.IsNullOrWhiteSpace(seed.AdminEmail) || string.IsNullOrWhiteSpace(seed.AdminPassword)) return;

        if (await context.Users.AnyAsync(u => u.SystemRole == SystemRole.Admin, cancellationToken)) return;

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        var created = User.Create(
            seed.AdminFullName, seed.AdminEmail, hasher.Hash(seed.AdminPassword), SystemRole.Admin, null, DateTime.UtcNow);

        if (created.IsFailure)
        {
            logger.LogError("The seed admin is invalid: {Error}", created.Error.Message);
            return;
        }

        context.Users.Add(created.Value);
        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed admin {Email} created", seed.AdminEmail);
    }
}
