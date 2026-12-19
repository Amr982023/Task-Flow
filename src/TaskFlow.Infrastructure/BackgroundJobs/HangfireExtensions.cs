using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.Infrastructure.BackgroundJobs;

public static class HangfireExtensions
{
    /// <summary>
    /// Hangfire runs inside the API process and stores its jobs in PostgreSQL (schema "hangfire").
    /// Use a direct (non-pooled) connection string: Hangfire relies on session-level locks.
    /// </summary>
    public static IServiceCollection AddHangfireInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = GetSettings(configuration);
        if (!settings.Enabled) return services;

        // appsettings.json ships these keys as empty strings, and "" is not null, so a plain ?? never falls back.
        var connectionString = configuration.GetConnectionString("HangfireConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("No connection string for Hangfire.");

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

        services.AddHangfireServer(options => options.WorkerCount = settings.WorkerCount);

        return services;
    }

    /// <summary>Opens the dashboard (basic auth) and schedules the recurring jobs.</summary>
    public static IApplicationBuilder UseHangfireInfrastructure(this IApplicationBuilder app, IConfiguration configuration)
    {
        var settings = GetSettings(configuration);
        if (!settings.Enabled) return app;

        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = new[] { new HangfireDashboardAuthorizationFilter(settings.DashboardUser, settings.DashboardPassword) },
            IgnoreAntiforgeryToken = true
        });

        var jobs = app.ApplicationServices.GetRequiredService<IRecurringJobManager>();

        // Pending emails: every minute.
        jobs.AddOrUpdate<IOutboxProcessor>(
            "outbox-processor", p => p.ProcessPendingAsync(CancellationToken.None), Cron.Minutely());

        // "Due soon" and "overdue" notifications: every 15 minutes.
        jobs.AddOrUpdate<IReminderService>(
            "due-date-reminders", s => s.SendRemindersAsync(CancellationToken.None), "*/15 * * * *");

        // Housekeeping: every night at 03:00 UTC.
        jobs.AddOrUpdate<IMaintenanceService>(
            "maintenance-cleanup", s => s.CleanupAsync(CancellationToken.None), Cron.Daily(3));

        return app;
    }

    private static HangfireSettings GetSettings(IConfiguration configuration)
        => configuration.GetSection(HangfireSettings.SectionName).Get<HangfireSettings>() ?? new HangfireSettings();
}
