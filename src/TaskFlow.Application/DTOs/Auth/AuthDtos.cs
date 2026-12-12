using System.ComponentModel.DataAnnotations;
using TaskFlow.Application.DTOs.Users;

namespace TaskFlow.Application.DTOs.Auth;

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(200)] string Password);

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(200, MinimumLength = 8)] string NewPassword);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
