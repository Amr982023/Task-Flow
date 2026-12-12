using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskReviewConfiguration : IEntityTypeConfiguration<TaskReview>
{
    public void Configure(EntityTypeBuilder<TaskReview> builder)
    {
        builder.ToTable("task_reviews", t =>
        {
            t.HasCheckConstraint("chk_task_reviews_decision", "decision IN ('Approved', 'Rejected')");
            t.HasCheckConstraint("chk_task_reviews_reason", "decision <> 'Rejected' OR reason IS NOT NULL");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Decision).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(r => new { r.ProjectId, r.TaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // Only a member of the project can review one of its tasks.
        builder.HasOne<ProjectMember>()
            .WithMany()
            .HasForeignKey(r => new { r.ProjectId, r.ReviewerUserId })
            .HasPrincipalKey(m => new { m.ProjectId, m.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.TaskId).HasDatabaseName("ix_task_reviews_task_id");
    }
}
