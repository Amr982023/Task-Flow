using Microsoft.Extensions.Options;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Application.Settings;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class TaskAttachmentService : TaskServiceBase, ITaskAttachmentService
{
    private static readonly Error EmptyFile = Error.Validation("Attachment.Empty", "The file is empty.");

    private static readonly Error NotAllowedNow = Error.Conflict(
        "Attachment.NotAllowedNow", "Employees can upload attachments while the task is in progress.");

    private readonly IFileStorage _storage;
    private readonly AttachmentSettings _settings;

    public TaskAttachmentService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IFileStorage storage,
        IOptions<AttachmentSettings> settings)
        : base(uow, currentUser, timeProvider, access)
    {
        _storage = storage;
        _settings = settings.Value;
    }

    public async Task<Result<IReadOnlyList<AttachmentDto>>> ListAsync(int taskId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var attachments = await Uow.TaskAttachments.GetByTaskAsync(taskId, cancellationToken);
        var names = await GetUserNamesAsync(attachments.Select(a => a.UploadedBy), cancellationToken);

        return attachments.Select(a => a.ToDto(NameOf(names, a.UploadedBy))).ToList();
    }

    public async Task<Result<AttachmentDto>> UploadAsync(
        int taskId,
        Stream content,
        string fileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;

        // Employees upload during task execution; Admin, Project Manager and Team Leader at any time.
        if (!tc.Project.CanManageTasks && tc.Task.Status != ProjectTaskStatus.InProgress) return NotAllowedNow;

        if (length <= 0) return EmptyFile;
        if (length > _settings.MaxFileSizeBytes)
            return Error.Validation("Attachment.TooLarge", $"The file exceeds the maximum size of {_settings.MaxFileSizeBytes / (1024 * 1024)} MB.");

        var safeName = Path.GetFileName(fileName);
        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(safeName)
            || !_settings.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return Error.Validation("Attachment.TypeNotAllowed", "This file type is not allowed.");

        var storageKey = $"{tc.Task.ProjectId}/{taskId}/{Guid.NewGuid():N}{extension}";
        await _storage.SaveAsync(content, storageKey, cancellationToken);

        var created = TaskAttachment.Create(taskId, tc.Project.UserId, safeName, storageKey, contentType, length, UtcNow);
        if (created.IsFailure)
        {
            await _storage.DeleteAsync(storageKey, cancellationToken);
            return created.Error;
        }

        try
        {
            await Uow.TaskAttachments.AddAsync(created.Value, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Do not leave an orphan file behind when the database write fails.
            await _storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }

        var names = await GetUserNamesAsync(new[] { tc.Project.UserId }, cancellationToken);
        return created.Value.ToDto(NameOf(names, tc.Project.UserId));
    }

    public async Task<Result<AttachmentDownload>> DownloadAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = await Uow.TaskAttachments.GetByIdAsync(attachmentId, cancellationToken);
        if (attachment is null) return ProjectTaskErrors.AttachmentNotFound;

        var loaded = await LoadVisibleTaskAsync(attachment.TaskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var stream = await _storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        if (stream is null) return ProjectTaskErrors.AttachmentNotFound;

        return new AttachmentDownload(stream, attachment.FileName, attachment.ContentType ?? "application/octet-stream");
    }

    public async Task<Result> DeleteAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = await Uow.TaskAttachments.GetByIdAsync(attachmentId, cancellationToken);
        if (attachment is null) return Result.Failure(ProjectTaskErrors.AttachmentNotFound);

        var loaded = await LoadVisibleTaskAsync(attachment.TaskId, cancellationToken);
        if (loaded.IsFailure) return Result.Failure(loaded.Error);

        var ctx = loaded.Value.Project;
        if (attachment.UploadedBy != ctx.UserId && !ctx.CanManageTasks)
            return Result.Failure(ProjectMemberErrors.InsufficientRole);

        Uow.TaskAttachments.Remove(attachment);
        await Uow.SaveChangesAsync(cancellationToken);
        await _storage.DeleteAsync(attachment.StorageKey, cancellationToken);

        return Result.Success();
    }
}
