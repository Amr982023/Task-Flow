using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.UnitTests.Domain;

public class ProjectTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Start = new(2026, 2, 1);

    private static Project NewProject(DateOnly? end = null)
        => Project.Create("Website", null, Start, end, Now).Value;

    [Fact]
    public void Create_starts_Active()
    {
        NewProject().Status.Should().Be(ProjectStatus.Active);
    }

    [Fact]
    public void Create_rejects_an_end_date_before_the_start_date()
    {
        var result = Project.Create("Website", null, Start, Start.AddDays(-1), Now);

        result.Error.Should().Be(ProjectErrors.InvalidDates);
    }

    [Fact]
    public void Create_requires_a_name()
    {
        Project.Create(" ", null, Start, null, Now).Error.Should().Be(ProjectErrors.NameRequired);
    }

    [Fact]
    public void Archive_then_Reactivate_round_trips()
    {
        var project = NewProject();

        project.Archive().IsSuccess.Should().BeTrue();
        project.Status.Should().Be(ProjectStatus.Archived);

        project.Reactivate().IsSuccess.Should().BeTrue();
        project.Status.Should().Be(ProjectStatus.Active);
    }

    [Fact]
    public void Cannot_archive_twice_or_reactivate_an_active_project()
    {
        var project = NewProject();

        project.Reactivate().IsFailure.Should().BeTrue();

        project.Archive();
        project.Archive().IsFailure.Should().BeTrue();
    }

    [Fact]
    public void An_archived_project_cannot_be_edited()
    {
        var project = NewProject();
        project.Archive();

        project.UpdateInfo("New name", null, Start, null).Error.Should().Be(ProjectErrors.Archived);
    }

    [Fact]
    public void Complete_is_an_explicit_step_only_from_Active()
    {
        var project = NewProject();

        project.Complete().IsSuccess.Should().BeTrue();
        project.Status.Should().Be(ProjectStatus.Completed);

        project.Complete().IsFailure.Should().BeTrue();
    }

    [Fact]
    public void ExtendEndDate_only_moves_the_end_date_forward()
    {
        var project = NewProject(end: Start.AddMonths(2));

        project.ExtendEndDate(Start.AddMonths(1)).Error.Should().Be(ProjectErrors.ExtensionDateInvalid);

        project.ExtendEndDate(Start.AddMonths(3)).IsSuccess.Should().BeTrue();
        project.EndDate.Should().Be(Start.AddMonths(3));
    }
}
