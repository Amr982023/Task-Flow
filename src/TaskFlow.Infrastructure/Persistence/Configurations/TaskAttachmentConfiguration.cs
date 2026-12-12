using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

public class TaskAttachmentConfiguration : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> builder)
    {
        builder.ToTable("task_attachments", t => t.HasCheckConstraint(
            "chk_attachment_file_size", "file_size IS NULL OR file_size >= 0"));

        builder.HasKey(a => a.Id);

        builder.Property(a => a.FileName).HasMaxLength(TaskAttachment.FileNameMaxLength).IsRequired();
        builder.Property(a => a.StorageKey).IsRequired();
        builder.Property(a => a.ContentType).HasMaxLength(150);

        builder.HasOne<ProjectTask>().WithMany().HasForeignKey(a => a.TaskId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UploadedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.TaskId).HasDatabaseName("ix_task_attachments_task_id");
    }
}
