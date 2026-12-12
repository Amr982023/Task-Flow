using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskAttachmentService
{
    Task<Result<IReadOnlyList<AttachmentDto>>> ListAsync(int taskId, CancellationToken cancellationToken = default);

    Task<Result<AttachmentDto>> UploadAsync(
        int taskId,
        Stream content,
        string fileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<Result<AttachmentDownload>> DownloadAsync(int attachmentId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int attachmentId, CancellationToken cancellationToken = default);
}
