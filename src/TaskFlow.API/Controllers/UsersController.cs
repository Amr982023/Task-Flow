using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] UserQuery query, CancellationToken ct)
        => Handle(await _users.SearchAsync(query, ct));

    /// <summary>Small active-user search used by pickers (add a member, assign a task).</summary>
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string? search, CancellationToken ct)
        => Handle(await _users.LookupAsync(search, ct));

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
        => Handle(await _users.GetByIdAsync(id, ct));

    [Authorize(Roles = "Admin")]
    [Idempotent]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
        => HandleCreated(await _users.CreateAsync(request, ct), user => $"/api/users/{user.Id}");

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => Handle(await _users.UpdateAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/system-role")]
    public async Task<IActionResult> ChangeSystemRole(int id, [FromBody] ChangeSystemRoleRequest request, CancellationToken ct)
        => Handle(await _users.ChangeSystemRoleAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetUserActiveRequest request, CancellationToken ct)
        => Handle(await _users.SetActiveAsync(id, request, ct));
}
