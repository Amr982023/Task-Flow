using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        builder.ToTable("tasks", t =>
        {
            t.HasCheckConstraint("chk_tasks_priority", "priority IN ('Low', 'Medium', 'High', 'Critical')");
            t.HasCheckConstraint("chk_tasks_status",
                "status IN ('Created', 'Assigned', 'InProgress', 'UnderReview', 'Completed', 'Cancelled')");
            t.HasCheckConstraint("chk_tasks_completed_at",
                "(status = 'Completed' AND completed_at IS NOT NULL) OR (status <> 'Completed' AND completed_at IS NULL)");
            t.HasCheckConstraint("chk_tasks_deletion",
                "is_deleted = FALSE OR (deleted_at IS NOT NULL AND deleted_by IS NOT NULL AND deletion_reason IS NOT NULL)");
            t.HasCheckConstraint("chk_tasks_completed_not_deleted", "NOT (status = 'Completed' AND is_deleted = TRUE)");
        });

        builder.HasKey(t => t.Id);

        // Other tables reference (project_id, id) so a row can never point to a task of another project.
        builder.HasAlternateKey(t => new { t.ProjectId, t.Id }).HasName("uq_tasks_project_id");

        builder.Property(t => t.Title).HasMaxLength(ProjectTask.TitleMaxLength).IsRequired();
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(t => t.Project).WithMany().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.DeletedBy).OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(t => t.Assignees).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Soft delete: deleted tasks disappear from every query (the row stays for the history).
        builder.HasQueryFilter(t => !t.IsDeleted);

        builder.Ignore(t => t.IsTerminal);

        builder.HasIndex(t => new { t.ProjectId, t.Status })
            .HasDatabaseName("ix_tasks_project_status")
            .HasFilter("is_deleted = FALSE");

        builder.HasIndex(t => t.CreatedBy).HasDatabaseName("ix_tasks_created_by");

        // Used by overdue detection and the reminders: only open, non-deleted tasks with a due date.
        builder.HasIndex(t => t.DueDate)
            .HasDatabaseName("ix_tasks_open_due_date")
            .HasFilter("due_date IS NOT NULL AND is_deleted = FALSE AND status NOT IN ('Completed', 'Cancelled')");

        builder.ConfigureRowVersion();
    }
}
