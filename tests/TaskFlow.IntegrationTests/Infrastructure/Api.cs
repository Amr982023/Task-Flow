using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Domain.Enums;

namespace TaskFlow.IntegrationTests.Infrastructure;

/// <summary>Small helpers so the tests read like the business scenario.</summary>
public static class Api
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public static Task<HttpResponseMessage> PostAsync<T>(this HttpClient client, string url, T body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body, options: Json) };
        if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> PutAsync<T>(this HttpClient client, string url, T body)
        => client.PutAsJsonAsync(url, body, Json);

    public static async Task<HttpClient> LoginAsync(TaskFlowApiFactory factory, string email, string password)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsync("/api/auth/login", new LoginRequest(email, password));
        var auth = await response.ReadAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }
}

/// <summary>
/// A ready project: an Admin, a Project Manager, two Team Leaders and two Employees,
/// all with their own authenticated HttpClient. Every scenario builds its own so tests never collide.
/// </summary>
public sealed class ProjectWorld
{
    private const string Password = "Passw0rd!123";

    public required TaskFlowApiFactory Factory { get; init; }
    public required HttpClient Admin { get; init; }
    public required HttpClient ProjectManager { get; init; }
    public required HttpClient TeamLeader1 { get; init; }
    public required HttpClient TeamLeader2 { get; init; }
    public required HttpClient Employee1 { get; init; }
    public required HttpClient Employee2 { get; init; }
    public required int ProjectId { get; init; }
    public required int ProjectManagerId { get; init; }
    public required int TeamLeader1Id { get; init; }
    public required int TeamLeader2Id { get; init; }
    public required int Employee1Id { get; init; }
    public required int Employee2Id { get; init; }

    public static async Task<ProjectWorld> CreateAsync(TaskFlowApiFactory factory)
    {
        var admin = await Api.LoginAsync(factory, TaskFlowApiFactory.AdminEmail, TaskFlowApiFactory.AdminPassword);
        var tag = Guid.NewGuid().ToString("N")[..8];

        async Task<(int Id, string Email)> NewUser(string role)
        {
            var email = $"{role}.{tag}@tests.local";
            var created = await admin.PostAsync("/api/users", new CreateUserRequest($"{role} {tag}", email, Password));
            return ((await created.ReadAsync<UserDto>()).Id, email);
        }

        var pm = await NewUser("pm");
        var tl1 = await NewUser("tl1");
        var tl2 = await NewUser("tl2");
        var e1 = await NewUser("emp1");
        var e2 = await NewUser("emp2");

        var projectResponse = await admin.PostAsync("/api/projects", new CreateProjectRequest(
            $"Project {tag}", "integration test", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), pm.Id));
        var project = await projectResponse.ReadAsync<ProjectDto>();

        var pmClient = await Api.LoginAsync(factory, pm.Email, Password);

        // The Project Manager builds the team.
        foreach (var (id, role) in new[]
                 {
                     (tl1.Id, ProjectRole.TeamLeader), (tl2.Id, ProjectRole.TeamLeader),
                     (e1.Id, ProjectRole.Employee), (e2.Id, ProjectRole.Employee)
                 })
        {
            var added = await pmClient.PostAsync($"/api/projects/{project.Id}/members", new AddProjectMemberRequest(id, role));
            added.IsSuccessStatusCode.Should().BeTrue(await added.Content.ReadAsStringAsync());
        }

        return new ProjectWorld
        {
            Factory = factory,
            Admin = admin,
            ProjectManager = pmClient,
            TeamLeader1 = await Api.LoginAsync(factory, tl1.Email, Password),
            TeamLeader2 = await Api.LoginAsync(factory, tl2.Email, Password),
            Employee1 = await Api.LoginAsync(factory, e1.Email, Password),
            Employee2 = await Api.LoginAsync(factory, e2.Email, Password),
            ProjectId = project.Id,
            ProjectManagerId = pm.Id,
            TeamLeader1Id = tl1.Id,
            TeamLeader2Id = tl2.Id,
            Employee1Id = e1.Id,
            Employee2Id = e2.Id
        };
    }

    public async Task<TaskDetailsDto> CreateTaskAsync(string title, params int[] assigneeIds)
    {
        var response = await ProjectManager.PostAsync(
            $"/api/projects/{ProjectId}/tasks",
            new CreateTaskRequest(title, null, TaskPriority.Medium, null, assigneeIds));

        return await response.ReadAsync<TaskDetailsDto>();
    }

    /// <summary>Creates a task assigned to Employee 1 and walks it to "Under Review".</summary>
    public async Task<TaskDetailsDto> CreateSubmittedTaskAsync(string title)
    {
        var task = await CreateTaskAsync(title, Employee1Id);

        (await Employee1.PostAsync($"/api/tasks/{task.Id}/start", new TaskActionRequest())).IsSuccessStatusCode.Should().BeTrue();
        var submitted = await Employee1.PostAsync($"/api/tasks/{task.Id}/submit", new TaskActionRequest());
        return await submitted.ReadAsync<TaskDetailsDto>();
    }
}
