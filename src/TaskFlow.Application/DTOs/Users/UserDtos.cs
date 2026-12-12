using System.ComponentModel.DataAnnotations;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Users;

public sealed record UserDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    SystemRole SystemRole,
    bool IsActive,
    DateTime CreatedAt,
    uint RowVersion);

public sealed record UserSummaryDto(int Id, string FullName, string Email);

public sealed record CreateUserRequest(
    [Required, StringLength(150)] string FullName,
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(200, MinimumLength = 8)] string Password,
    SystemRole SystemRole = SystemRole.StandardUser,
    [StringLength(30)] string? Phone = null);

public sealed record UpdateUserRequest(
    [Required, StringLength(150)] string FullName,
    [StringLength(30)] string? Phone,
    uint? RowVersion = null);

public sealed record ChangeSystemRoleRequest(SystemRole SystemRole, uint? RowVersion = null);

public sealed record SetUserActiveRequest(bool IsActive, uint? RowVersion = null);

public class UserQuery : PaginationParams
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public SystemRole? SystemRole { get; set; }
}
