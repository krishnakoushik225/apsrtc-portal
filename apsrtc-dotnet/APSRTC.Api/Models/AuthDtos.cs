using System.ComponentModel.DataAnnotations;

namespace APSRTC.Api.Models;

public sealed class LoginRequestDto
{
    [Required]
    public string Id { get; set; } = default!;

    [Required]
    public string Password { get; set; } = default!;
}

public class BaseUserDto
{
    [Required]
    public string Id { get; set; } = default!;

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = default!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = default!;

    [Required]
    public string ContactNumber { get; set; } = default!;

    [Required]
    public string Category { get; set; } = default!;

    [Required]
    public string District { get; set; } = default!;

    [Required]
    public string Depo { get; set; } = default!;
}

public sealed class UserRequestDto : BaseUserDto
{
    [Required]
    public string Password { get; set; } = default!;
}

public sealed class UserResponseDto : BaseUserDto
{
    public DateOnly CreatedDate { get; set; }
}

public sealed class ForgotPasswordRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = default!;
}

public sealed class ValidateOtpRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = default!;

    [Required]
    public string Otp { get; set; } = default!;
}

public class ChangePasswordRequestDto
{
    [Required]
    public string NewPassword { get; set; } = default!;

    [Required]
    public string ConfirmPassword { get; set; } = default!;
}

public sealed class UpdatePasswordDto : ChangePasswordRequestDto
{
    [Required]
    public string CurrentPassword { get; set; } = default!;
}