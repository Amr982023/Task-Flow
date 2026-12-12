using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskFlow.Application.Caching;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Jobs;
using TaskFlow.Application.Services;
using TaskFlow.Application.Settings;

namespace TaskFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.Configure<AttachmentSettings>(configuration.GetSection(AttachmentSettings.SectionName));
        services.Configure<BackgroundJobSettings>(configuration.GetSection(BackgroundJobSettings.SectionName));
        services.Configure<IdempotencySettings>(configuration.GetSection(IdempotencySettings.SectionName));

        services.AddCaching(configuration);

        // Helpers used by the services
        services.AddScoped<IProjectAccessService, ProjectAccessService>();
        services.AddScoped<IActivityLogger, ActivityLogger>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddScoped<TaskDetailsBuilder>();

        // Services (the API only sees the interfaces)
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectMemberService, ProjectMemberService>();
        services.AddScoped<IProjectExtensionService, ProjectExtensionService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITaskWorkflowService, TaskWorkflowService>();
        services.AddScoped<ITaskDependencyService, TaskDependencyService>();
        services.AddScoped<ITaskCommentService, TaskCommentService>();
        services.AddScoped<ITaskAttachmentService, TaskAttachmentService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IActivityLogService, ActivityLogService>();
        services.AddScoped<IIdempotencyService, IdempotencyService>();

        // Background job logic (scheduled by Hangfire in the Infrastructure layer)
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();

        return services;
    }
}
