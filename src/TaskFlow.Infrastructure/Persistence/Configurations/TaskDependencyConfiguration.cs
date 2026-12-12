using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("task_dependencies", t => t.HasCheckConstraint(
            "chk_no_self_dependency", "predecessor_task_id <> dependent_task_id"));

        builder.HasKey(d => new { d.ProjectId, d.PredecessorTaskId, d.DependentTaskId });

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(d => new { d.ProjectId, d.PredecessorTaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(d => new { d.ProjectId, d.DependentTaskId })
            .HasPrincipalKey(t => new { t.ProjectId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.ProjectId, d.DependentTaskId })
            .HasDatabaseName("ix_task_dependencies_dependent");
    }
}
