using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects", t =>
        {
            t.HasCheckConstraint("chk_projects_status", "status IN ('Active', 'Archived', 'Completed')");
            t.HasCheckConstraint("chk_project_dates", "end_date IS NULL OR end_date >= start_date");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Ignore(p => p.IsActive);

        builder.ConfigureRowVersion();
    }
}
