using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("task_comments");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content).HasMaxLength(TaskComment.ContentMaxLength).IsRequired();

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(c => new { c.ProjectId, c.TaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProjectMember>()
            .WithMany()
            .HasForeignKey(c => new { c.ProjectId, c.UserId })
            .HasPrincipalKey(m => new { m.ProjectId, m.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.TaskId, c.CreatedAt }).HasDatabaseName("ix_task_comments_task_created");
    }
}
