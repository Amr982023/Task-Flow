using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskAssigneeConfiguration : IEntityTypeConfiguration<TaskAssignee>
{
    public void Configure(EntityTypeBuilder<TaskAssignee> builder)
    {
        builder.ToTable("task_assignees");

        builder.HasKey(a => new { a.ProjectId, a.TaskId, a.UserId });

        // The task must belong to the same project...
        builder.HasOne<ProjectTask>()
            .WithMany(t => t.Assignees)
            .HasForeignKey(a => new { a.ProjectId, a.TaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // ...and so must the assignee: he has to be a member of that project.
        builder.HasOne<ProjectMember>()
            .WithMany()
            .HasForeignKey(a => new { a.ProjectId, a.UserId })
            .HasPrincipalKey(m => new { m.ProjectId, m.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.UserId).HasDatabaseName("ix_task_assignees_user_id");
    }
}
