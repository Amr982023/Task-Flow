namespace TaskFlow.Domain.ReadModels;

public sealed record TaskCommentReadModel(int Id, int TaskId, int UserId, string UserFullName, string Content, DateTime CreatedAt);
