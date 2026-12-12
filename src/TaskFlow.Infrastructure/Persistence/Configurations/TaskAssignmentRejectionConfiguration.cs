using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskAssignmentRejectionConfiguration : IEntityTypeConfiguration<TaskAssignmentRejection>
{
    public void Configure(EntityTypeBuilder<TaskAssignmentRejection> builder)
    {
        builder.ToTable("task_assignment_rejections", t =>
        {
            t.HasCheckConstraint("chk_assignment_rejections_status", "status IN ('Pending', 'Handled')");
            t.HasCheckConstraint("chk_assignment_rejections_handled",
                "(status = 'Pending' AND handled_by IS NULL AND handled_at IS NULL) OR (status = 'Handled' AND handled_by IS NOT NULL AND handled_at IS NOT NULL)");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Reason).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(r => new { r.ProjectId, r.TaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // Not tied to task_assignees: the employee may be unassigned after the rejection is handled.
        builder.HasOne<ProjectMember>()
            .WithMany()
            .HasForeignKey(r => new { r.ProjectId, r.UserId })
            .HasPrincipalKey(m => new { m.ProjectId, m.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.HandledBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ProjectId, r.CreatedAt })
            .HasDatabaseName("ix_assignment_rejections_pending")
            .HasFilter("status = 'Pending'");

        builder.ConfigureRowVersion();
    }
}
