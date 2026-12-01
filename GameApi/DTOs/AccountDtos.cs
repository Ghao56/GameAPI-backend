using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public sealed record MeResponse(
    int Id,
    string Username,
    string Role,
    string AccountCode,
    int Balance,
    DateTime CreatedAt);

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string NewPassword { get; set; } = string.Empty;
}
