using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.UnitTests.Domain;

public class ProjectMemberTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static ProjectMember NewMember(ProjectRole role = ProjectRole.Employee)
        => ProjectMember.Create(projectId: 1, userId: 2, role, Now);

    [Fact]
    public void Remove_is_a_soft_remove_that_keeps_the_row()
    {
        var member = NewMember();

        member.Remove(Now.AddDays(1)).IsSuccess.Should().BeTrue();

        member.IsActive.Should().BeFalse();
        member.LeftAt.Should().Be(Now.AddDays(1));
    }

    [Fact]
    public void Cannot_remove_a_member_who_already_left()
    {
        var member = NewMember();
        member.Remove(Now);

        member.Remove(Now).Error.Should().Be(ProjectMemberErrors.NotActive);
    }

    [Fact]
    public void Rejoin_reuses_the_same_row_with_the_new_role()
    {
        var member = NewMember();
        member.Remove(Now);

        member.Rejoin(ProjectRole.TeamLeader, Now.AddDays(5)).IsSuccess.Should().BeTrue();

        member.IsActive.Should().BeTrue();
        member.Role.Should().Be(ProjectRole.TeamLeader);
        member.LeftAt.Should().BeNull();
    }

    [Fact]
    public void Cannot_rejoin_while_still_active()
    {
        NewMember().Rejoin(ProjectRole.Employee, Now).Error.Should().Be(ProjectMemberErrors.AlreadyActive);
    }

    [Fact]
    public void ChangeRole_works_only_for_active_members()
    {
        var member = NewMember();
        member.ChangeRole(ProjectRole.TeamLeader).IsSuccess.Should().BeTrue();

        member.Remove(Now);
        member.ChangeRole(ProjectRole.Employee).Error.Should().Be(ProjectMemberErrors.NotActive);
    }
}
