using System.Net;
using System.Net.Http.Json;
using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Enums;
using TaskFlow.IntegrationTests.Infrastructure;

namespace TaskFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class WorkflowIntegrationTests
{
    private readonly TaskFlowApiFactory _factory;

    public WorkflowIntegrationTests(TaskFlowApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_rejected()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/auth/login",
            new LoginRequest(TaskFlowApiFactory.AdminEmail, "wrong-password"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Requests_without_a_token_are_rejected()
    {
        var response = await _factory.CreateClient().GetAsync("/api/projects");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_lifecycle_from_creation_to_completion()
    {
        var world = await ProjectWorld.CreateAsync(_factory);

        var task = await world.CreateTaskAsync("Lifecycle task", world.Employee1Id);
        task.Status.Should().Be(ProjectTaskStatus.Assigned);

        var started = await (await world.Employee1.PostAsync($"/api/tasks/{task.Id}/start", new TaskActionRequest()))
            .ReadAsync<TaskDetailsDto>();
        started.Status.Should().Be(ProjectTaskStatus.InProgress);

        var submitted = await (await world.Employee1.PostAsync($"/api/tasks/{task.Id}/submit", new TaskActionRequest()))
            .ReadAsync<TaskDetailsDto>();
        submitted.Status.Should().Be(ProjectTaskStatus.UnderReview);

        // Rejecting needs a reason and sends the task back to In Progress.
        var rejectedWithoutReason = await world.TeamLeader1.PostAsync($"/api/tasks/{task.Id}/reject", new RejectTaskRequest(""));
        rejectedWithoutReason.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var rejected = await (await world.TeamLeader1.PostAsync($"/api/tasks/{task.Id}/reject", new RejectTaskRequest("needs more detail")))
            .ReadAsync<TaskDetailsDto>();
        rejected.Status.Should().Be(ProjectTaskStatus.InProgress);

        await world.Employee1.PostAsync($"/api/tasks/{task.Id}/submit", new TaskActionRequest());

        var completed = await (await world.TeamLeader1.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest()))
            .ReadAsync<TaskDetailsDto>();
        completed.Status.Should().Be(ProjectTaskStatus.Completed);

        // A completed task is immutable.
        var edit = await world.ProjectManager.PutAsync($"/api/tasks/{task.Id}",
            new UpdateTaskRequest("Changed", null, TaskPriority.High, null));
        edit.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var history = await (await world.ProjectManager.GetAsync($"/api/tasks/{task.Id}/history")).ReadAsync<TaskHistoryDto>();
        history.StatusHistory.Select(h => h.NewStatus).Should().ContainInOrder(
            ProjectTaskStatus.Created, ProjectTaskStatus.Assigned, ProjectTaskStatus.InProgress,
            ProjectTaskStatus.UnderReview, ProjectTaskStatus.InProgress, ProjectTaskStatus.UnderReview,
            ProjectTaskStatus.Completed);
    }

    [Fact]
    public async Task Only_a_team_leader_can_review_a_task()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var task = await world.CreateSubmittedTaskAsync("Review rules");

        // Not the Project Manager, not even the Admin.
        (await world.ProjectManager.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await world.Admin.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await world.TeamLeader1.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_employee_cannot_create_tasks()
    {
        var world = await ProjectWorld.CreateAsync(_factory);

        var response = await world.Employee1.PostAsync($"/api/projects/{world.ProjectId}/tasks",
            new CreateTaskRequest("Not allowed", null));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_employee_only_sees_his_own_tasks()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var mine = await world.CreateTaskAsync("Mine", world.Employee1Id);
        var theirs = await world.CreateTaskAsync("Theirs", world.Employee2Id);

        var list = await (await world.Employee1.GetAsync($"/api/projects/{world.ProjectId}/tasks"))
            .ReadAsync<PagedResult<TaskListItemDto>>();

        list.Items.Select(t => t.Id).Should().Contain(mine.Id).And.NotContain(theirs.Id);
        (await world.Employee1.GetAsync($"/api/tasks/{theirs.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Finish_to_start_dependency_blocks_starting_and_cycles_are_refused()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var first = await world.CreateTaskAsync("First", world.Employee1Id);
        var second = await world.CreateTaskAsync("Second", world.Employee1Id);

        // "Second" cannot start before "First" is completed.
        (await world.ProjectManager.PostAsync($"/api/tasks/{second.Id}/dependencies", new AddDependencyRequest(first.Id)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await world.Employee1.PostAsync($"/api/tasks/{second.Id}/start", new TaskActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // First depends on Second would close a loop.
        (await world.ProjectManager.PostAsync($"/api/tasks/{first.Id}/dependencies", new AddDependencyRequest(second.Id)))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Finish the first task, then the second one can start.
        await world.Employee1.PostAsync($"/api/tasks/{first.Id}/start", new TaskActionRequest());
        await world.Employee1.PostAsync($"/api/tasks/{first.Id}/submit", new TaskActionRequest());
        await world.TeamLeader1.PostAsync($"/api/tasks/{first.Id}/approve", new TaskActionRequest());

        (await world.Employee1.PostAsync($"/api/tasks/{second.Id}/start", new TaskActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_member_with_open_tasks_cannot_be_removed_from_the_project()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        await world.CreateTaskAsync("Open work", world.Employee2Id);

        var response = await world.ProjectManager.DeleteAsync($"/api/projects/{world.ProjectId}/members/{world.Employee2Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Only_one_project_manager_per_project_and_replacing_removes_the_previous_one()
    {
        var world = await ProjectWorld.CreateAsync(_factory);

        // The Project Manager cannot appoint another Project Manager.
        (await world.ProjectManager.PutAsync($"/api/projects/{world.ProjectId}/members/{world.TeamLeader1Id}/role",
                new TaskFlow.Application.DTOs.Projects.ChangeMemberRoleRequest(ProjectRole.ProjectManager)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Admin replaces him: the old manager leaves the project automatically.
        (await world.Admin.PutAsync($"/api/projects/{world.ProjectId}/manager",
                new TaskFlow.Application.DTOs.Projects.ReplaceProjectManagerRequest(world.TeamLeader1Id)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await world.ProjectManager.GetAsync($"/api/projects/{world.ProjectId}"))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
