using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("activity_logs");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Action).HasConversion<string>().HasMaxLength(150).IsRequired();
        builder.Property(l => l.Details).HasColumnType("jsonb");

        builder.HasOne<User>().WithMany().HasForeignKey(l => l.ActorUserId).OnDelete(DeleteBehavior.Restrict);

        // The history is kept even if a project is deleted (the project id stays in the details).
        builder.HasOne<Project>().WithMany().HasForeignKey(l => l.ProjectId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<ProjectTask>().WithMany().HasForeignKey(l => l.TaskId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.ProjectId, l.CreatedAt })
            .HasDatabaseName("ix_activity_logs_project_created")
            .IsDescending(false, true);

        builder.HasIndex(l => new { l.TaskId, l.CreatedAt })
            .HasDatabaseName("ix_activity_logs_task_created")
            .IsDescending(false, true);
    }
}
