using System.Net;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.IntegrationTests.Infrastructure;

namespace TaskFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ConcurrencyAndIdempotencyTests
{
    private readonly TaskFlowApiFactory _factory;

    public ConcurrencyAndIdempotencyTests(TaskFlowApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Two_team_leaders_reviewing_the_same_task_at_once_only_one_wins()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var task = await world.CreateSubmittedTaskAsync("Race for the review");

        var approve1 = world.TeamLeader1.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest(task.RowVersion));
        var approve2 = world.TeamLeader2.PostAsync($"/api/tasks/{task.Id}/approve", new TaskActionRequest(task.RowVersion));

        var statuses = (await Task.WhenAll(approve1, approve2)).Select(r => r.StatusCode).ToList();

        statuses.Should().Contain(HttpStatusCode.OK);
        statuses.Should().Contain(HttpStatusCode.Conflict);
        statuses.Count(s => s == HttpStatusCode.OK).Should().Be(1);
    }

    [Fact]
    public async Task Editing_with_a_stale_row_version_is_rejected_instead_of_overwriting()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var task = await world.CreateTaskAsync("Edited by two people");

        // Both read the task at the same version...
        var staleVersion = task.RowVersion;

        // ...the Team Leader saves first...
        var first = await world.TeamLeader1.PutAsync($"/api/tasks/{task.Id}",
            new UpdateTaskRequest("Team leader title", null, TaskPriority.High, null, staleVersion));
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        // ...so the Project Manager's save would silently overwrite it: it must be refused.
        var second = await world.ProjectManager.PutAsync($"/api/tasks/{task.Id}",
            new UpdateTaskRequest("Manager title", null, TaskPriority.Low, null, staleVersion));
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var current = await (await world.ProjectManager.GetAsync($"/api/tasks/{task.Id}")).ReadAsync<TaskDetailsDto>();
        current.Title.Should().Be("Team leader title");
    }

    [Fact]
    public async Task Retrying_a_create_with_the_same_idempotency_key_creates_only_one_task()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var key = Guid.NewGuid().ToString();
        var body = new CreateTaskRequest("Created once", null, TaskPriority.Medium, null, null);
        var url = $"/api/projects/{world.ProjectId}/tasks";

        var first = await world.ProjectManager.PostAsync(url, body, key);
        var retry = await world.ProjectManager.PostAsync(url, body, key);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        retry.StatusCode.Should().Be(HttpStatusCode.Created);
        retry.Headers.Contains("Idempotency-Replayed").Should().BeTrue();

        var firstTask = await first.ReadAsync<TaskDetailsDto>();
        var retriedTask = await retry.ReadAsync<TaskDetailsDto>();
        retriedTask.Id.Should().Be(firstTask.Id);

        var list = await (await world.ProjectManager.GetAsync(url)).ReadAsync<PagedResult<TaskListItemDto>>();
        list.Items.Count(t => t.Title == "Created once").Should().Be(1);
    }

    [Fact]
    public async Task Concurrent_requests_with_the_same_key_create_only_one_task()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var key = Guid.NewGuid().ToString();
        var body = new CreateTaskRequest("Double click", null, TaskPriority.Medium, null, null);
        var url = $"/api/projects/{world.ProjectId}/tasks";

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => world.ProjectManager.PostAsync(url, body, key)));

        // One request runs the operation; the others get the stored response or a "still processing" conflict.
        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created || r.StatusCode == HttpStatusCode.Conflict);

        var list = await (await world.ProjectManager.GetAsync(url)).ReadAsync<PagedResult<TaskListItemDto>>();
        list.Items.Count(t => t.Title == "Double click").Should().Be(1);
    }

    [Fact]
    public async Task The_same_key_with_a_different_request_is_refused()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var key = Guid.NewGuid().ToString();
        var url = $"/api/projects/{world.ProjectId}/tasks";

        var first = await world.ProjectManager.PostAsync(url, new CreateTaskRequest("Original", null), key);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var different = await world.ProjectManager.PostAsync(url, new CreateTaskRequest("Something else", null), key);
        different.StatusCode.Should().Be((HttpStatusCode)422);
    }

    [Fact]
    public async Task A_failed_request_does_not_burn_the_idempotency_key()
    {
        var world = await ProjectWorld.CreateAsync(_factory);
        var key = Guid.NewGuid().ToString();
        var url = $"/api/projects/{world.ProjectId}/tasks";

        // An employee is not allowed to create tasks, so the request fails with 403.
        var denied = await world.Employee1.PostAsync(url, new CreateTaskRequest("Denied", null), key);
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Failed responses are not stored: the key is released, so the retry runs again
        // (it is answered by the server, not replayed, and no "replayed" header is present).
        var again = await world.Employee1.PostAsync(url, new CreateTaskRequest("Denied", null), key);
        again.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        again.Headers.Contains("Idempotency-Replayed").Should().BeFalse();
    }
}
