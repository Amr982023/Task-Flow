using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api")]
public class TaskAttachmentsController : ApiControllerBase
{
    private readonly ITaskAttachmentService _attachments;

    public TaskAttachmentsController(ITaskAttachmentService attachments)
    {
        _attachments = attachments;
    }

    [HttpGet("tasks/{taskId:int}/attachments")]
    public async Task<IActionResult> List(int taskId, CancellationToken ct)
        => Handle(await _attachments.ListAsync(taskId, ct));

    /// <summary>multipart/form-data with a single "file" part. Size and type limits come from the Attachments settings.</summary>
    [HttpPost("tasks/{taskId:int}/attachments")]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int taskId, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var result = await _attachments.UploadAsync(taskId, stream, file.FileName, file.ContentType, file.Length, ct);
        return HandleCreated(result, a => $"/api/attachments/{a.Id}/download");
    }

    [HttpGet("attachments/{attachmentId:int}/download")]
    public async Task<IActionResult> Download(int attachmentId, CancellationToken ct)
    {
        var result = await _attachments.DownloadAsync(attachmentId, ct);
        if (result.IsFailure) return ToProblem(result.Error);

        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    [HttpDelete("attachments/{attachmentId:int}")]
    public async Task<IActionResult> Delete(int attachmentId, CancellationToken ct)
        => Handle(await _attachments.DeleteAsync(attachmentId, ct));
}
