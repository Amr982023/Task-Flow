using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>Metadata of an uploaded file. The file itself lives in storage under StorageKey.</summary>
public class TaskAttachment : BaseEntity
{
    public const int FileNameMaxLength = 255;

    private TaskAttachment() { }

    public int TaskId { get; private set; }
    public int UploadedBy { get; private set; }
    public string FileName { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public string? ContentType { get; private set; }
    public long? FileSize { get; private set; }
    public DateTime UploadedAt { get; private set; }

    public static Result<TaskAttachment> Create(
        int taskId,
        int uploadedBy,
        string fileName,
        string storageKey,
        string? contentType,
        long? fileSize,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(storageKey))
            return ProjectTaskErrors.FileNameRequired;

        if (fileSize is < 0) return ProjectTaskErrors.InvalidFileSize;

        return new TaskAttachment
        {
            TaskId = taskId,
            UploadedBy = uploadedBy,
            FileName = fileName.Trim(),
            StorageKey = storageKey,
            ContentType = TextNormalizer.Optional(contentType),
            FileSize = fileSize,
            UploadedAt = utcNow
        };
    }
}
