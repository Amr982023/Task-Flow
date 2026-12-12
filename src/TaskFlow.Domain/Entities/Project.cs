using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

public class Project : BaseEntity, IVersioned
{
    public const int NameMaxLength = 150;

    private Project() { }

    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public ProjectStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public uint RowVersion { get; private set; }

    public bool IsActive => Status == ProjectStatus.Active;

    public static Result<Project> Create(string name, string? description, DateOnly startDate, DateOnly? endDate, DateTime utcNow)
    {
        var validation = Validate(name, startDate, endDate);
        if (validation.IsFailure) return validation.Error;

        return new Project
        {
            Name = name.Trim(),
            Description = TextNormalizer.Optional(description),
            StartDate = startDate,
            EndDate = endDate,
            Status = ProjectStatus.Active,
            CreatedAt = utcNow
        };
    }

    /// <summary>Core information can only be changed by Admin (checked in the service layer).</summary>
    public Result UpdateInfo(string name, string? description, DateOnly startDate, DateOnly? endDate)
    {
        if (Status == ProjectStatus.Archived) return Result.Failure(ProjectErrors.Archived);

        var validation = Validate(name, startDate, endDate);
        if (validation.IsFailure) return validation;

        Name = name.Trim();
        Description = TextNormalizer.Optional(description);
        StartDate = startDate;
        EndDate = endDate;
        return Result.Success();
    }

    public Result EnsureActive()
        => IsActive ? Result.Success() : Result.Failure(ProjectErrors.NotActive);

    public Result Archive()
    {
        if (Status == ProjectStatus.Archived)
            return Result.Failure(ProjectErrors.InvalidStatusTransition(Status, ProjectStatus.Archived));

        Status = ProjectStatus.Archived;
        return Result.Success();
    }

    public Result Reactivate()
    {
        if (Status != ProjectStatus.Archived)
            return Result.Failure(ProjectErrors.InvalidStatusTransition(Status, ProjectStatus.Active));

        Status = ProjectStatus.Active;
        return Result.Success();
    }

    /// <summary>Project completion is an explicit decision (Project Manager or Admin).</summary>
    public Result Complete()
    {
        if (Status != ProjectStatus.Active)
            return Result.Failure(ProjectErrors.InvalidStatusTransition(Status, ProjectStatus.Completed));

        Status = ProjectStatus.Completed;
        return Result.Success();
    }

    /// <summary>Applies an approved end-date extension.</summary>
    public Result ExtendEndDate(DateOnly newEndDate)
    {
        if (Status != ProjectStatus.Active) return Result.Failure(ProjectErrors.NotActive);

        if (newEndDate < StartDate || (EndDate.HasValue && newEndDate <= EndDate.Value))
            return Result.Failure(ProjectErrors.ExtensionDateInvalid);

        EndDate = newEndDate;
        return Result.Success();
    }

    private static Result Validate(string name, DateOnly startDate, DateOnly? endDate)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result.Failure(ProjectErrors.NameRequired);
        if (name.Trim().Length > NameMaxLength) return Result.Failure(ProjectErrors.NameTooLong);
        if (endDate.HasValue && endDate.Value < startDate) return Result.Failure(ProjectErrors.InvalidDates);
        return Result.Success();
    }
}
