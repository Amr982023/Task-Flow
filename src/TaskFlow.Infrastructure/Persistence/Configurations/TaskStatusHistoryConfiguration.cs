using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskStatusHistoryConfiguration : IEntityTypeConfiguration<TaskStatusHistory>
{
    private const string Statuses = "'Created', 'Assigned', 'InProgress', 'UnderReview', 'Completed', 'Cancelled'";

    public void Configure(EntityTypeBuilder<TaskStatusHistory> builder)
    {
        builder.ToTable("task_status_history", t =>
        {
            t.HasCheckConstraint("chk_task_status_history_old", $"old_status IS NULL OR old_status IN ({Statuses})");
            t.HasCheckConstraint("chk_task_status_history_new", $"new_status IN ({Statuses})");
        });

        builder.HasKey(h => h.Id);

        builder.Property(h => h.OldStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.NewStatus).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<ProjectTask>().WithMany().HasForeignKey(h => h.TaskId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(h => h.ChangedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => new { h.TaskId, h.ChangedAt }).HasDatabaseName("ix_task_status_history_task");
    }
}
