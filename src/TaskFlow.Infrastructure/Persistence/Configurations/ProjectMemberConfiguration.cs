using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("project_members", t =>
        {
            t.HasCheckConstraint("chk_project_members_role", "role IN ('ProjectManager', 'TeamLeader', 'Employee')");
            t.HasCheckConstraint("chk_project_members_left",
                "(is_active = TRUE AND left_at IS NULL) OR (is_active = FALSE AND left_at IS NOT NULL)");
        });

        // One role per user per project.
        builder.HasKey(m => new { m.ProjectId, m.UserId });

        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<Project>().WithMany().HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);

        // At most one ACTIVE Project Manager per project (a project may temporarily have none).
        // The filter must match the stored string value.
        builder.HasIndex(m => m.ProjectId)
            .IsUnique()
            .HasDatabaseName("ux_project_one_manager")
            .HasFilter("role = 'ProjectManager' AND is_active = TRUE");

        builder.HasIndex(m => m.UserId)
            .HasDatabaseName("ix_project_members_user_active")
            .HasFilter("is_active = TRUE");

        builder.ConfigureRowVersion();
    }
}
