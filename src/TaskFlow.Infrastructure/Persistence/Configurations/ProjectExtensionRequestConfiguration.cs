using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class ProjectExtensionRequestConfiguration : IEntityTypeConfiguration<ProjectExtensionRequest>
{
    public void Configure(EntityTypeBuilder<ProjectExtensionRequest> builder)
    {
        builder.ToTable("project_extension_requests", t => t.HasCheckConstraint(
            "chk_extension_requests_status", "status IN ('Pending', 'Approved', 'Rejected')"));

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Reason).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<Project>().WithMany().HasForeignKey(r => r.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.RequestedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.DecidedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ProjectId, r.Status }).HasDatabaseName("ix_extension_requests_project_status");

        builder.ConfigureRowVersion();
    }
}
