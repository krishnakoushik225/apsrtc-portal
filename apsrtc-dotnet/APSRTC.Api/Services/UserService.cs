using APSRTC.Api.Data;
using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;
using APSRTC.Api.Security;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace APSRTC.Api.Services;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(UserRequestDto dto);
    Task<UserResponseDto> HandleLoginAsync(LoginRequestDto dto);
    Task<UserResponseDto> UpdatePasswordAsync(UpdatePasswordDto dto, string userId);
    Task<(string Message, string ResetToken)> ForgotPasswordAsync(string email);
    Task<(bool Ok, string Message, string? VerifiedToken)> ValidateOtpAsync(string token, string otp, string expectedPurpose);
    Task<(bool Ok, string Message)> CreateNewPasswordAsync(ChangePasswordRequestDto dto, string verifiedToken, string expectedPurpose);
    Task<DutyResponseDto> GetCurrentDutyAsync(string id);
    Task<DutyResponseDto> GetPreviousDutyAsync(string id);
}

public sealed class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly IOtpService _otp;
    private readonly IEmailService _email;

    public UserService(AppDbContext db, IJwtTokenService jwt, IOtpService otp, IEmailService email)
    {
        _db = db;
        _jwt = jwt;
        _otp = otp;
        _email = email;
    }

    public async Task<UserResponseDto> CreateUserAsync(UserRequestDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Id == dto.Id))
            throw new InvalidOperationException($"Already an user exists with ID : {dto.Id}");
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower()))
            throw new InvalidOperationException($"Already an user exists with email : {dto.Email}");
        if (await _db.Users.AnyAsync(u => u.ContactNumber == dto.ContactNumber))
            throw new InvalidOperationException($"Already user exists with the contact number : {dto.ContactNumber}");

        var user = new User
        {
            Id = dto.Id,
            Name = dto.Name,
            Email = dto.Email,
            ContactNumber = dto.ContactNumber,
            Category = dto.Category.ToUpperInvariant(),
            District = dto.District,
            Depo = dto.Depo,
            Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            CreatedDate = DateOnly.FromDateTime(DateTime.Now)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return ToResponseDto(user);
    }

    public async Task<UserResponseDto> HandleLoginAsync(LoginRequestDto dto)
    {
        var loginId = dto.Id?.Trim() ?? string.Empty;

        // Support either employee ID or email in the login "id" field.
        var user = await _db.Users.FirstOrDefaultAsync(u =>
                       u.Id == loginId ||
                       u.Email.ToLower() == loginId.ToLower())
                   ?? throw new InvalidOperationException($"User not found with ID : {dto.Id}");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.Password))
            throw new InvalidOperationException("Please enter correct password!");

        return ToResponseDto(user);
    }

    public async Task<UserResponseDto> UpdatePasswordAsync(UpdatePasswordDto dto, string userId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId)
                   ?? throw new InvalidOperationException($"User not found with ID: {userId}");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.Password))
            throw new InvalidOperationException("Current password is incorrect");
        if (dto.NewPassword != dto.ConfirmPassword)
            throw new InvalidOperationException("New password and Confirm password do not match");

        user.Password = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _db.SaveChangesAsync();

        return ToResponseDto(user);
    }

    public async Task<(string Message, string ResetToken)> ForgotPasswordAsync(string email)
    {
        var exists = await _db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower());
        if (!exists)
            throw new InvalidOperationException("Email not found. Please register!");

        var otp = await _otp.GenerateOtpAsync(email);
        await _email.SendOtpEmailAsync(email, otp);

        var resetToken = _jwt.GeneratePasswordResetToken(email, "password_reset");
        return ("OTP sent successfully!", resetToken);
    }

    public async Task<(bool Ok, string Message, string? VerifiedToken)> ValidateOtpAsync(
        string token,
        string otp,
        string expectedPurpose)
    {
        var principal = _jwt.ValidateRawToken(token);
        if (principal == null)
            return (false, "Invalid or expired token", null);

        var purpose = principal.FindFirst("purpose")?.Value;
        if (!string.Equals(purpose, expectedPurpose, StringComparison.Ordinal))
            return (false, "Invalid token purpose", null);

        var email = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? principal.FindFirst("sub")?.Value;
        if (email == null)
            return (false, "Invalid token", null);

        var ok = await _otp.ValidateOtpAsync(email, otp);
        if (!ok)
            return (false, "Invalid or expired OTP", null);

        var verifiedToken = _jwt.GeneratePasswordResetToken(email, "password_reset_verified");
        return (true, "OTP verified successfully!", verifiedToken);
    }

    public async Task<(bool Ok, string Message)> CreateNewPasswordAsync(
        ChangePasswordRequestDto dto,
        string verifiedToken,
        string expectedPurpose)
    {
        if (dto.NewPassword != dto.ConfirmPassword)
            return (false, "Password and Confirm password didn’t match!");

        var principal = _jwt.ValidateRawToken(verifiedToken);
        if (principal == null)
            return (false, "Invalid or expired token");

        var purpose = principal.FindFirst("purpose")?.Value;
        if (!string.Equals(purpose, expectedPurpose, StringComparison.Ordinal))
            return (false, "Invalid token purpose");

        var email = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? principal.FindFirst("sub")?.Value;
        if (email == null)
            return (false, "Invalid token");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        if (user == null)
            return (false, "User not found");

        user.Password = BCrypt.Net.BCrypt.HashPassword(dto.ConfirmPassword);
        await _db.SaveChangesAsync();

        return (true, "Password changed successfully!");
    }

    public async Task<DutyResponseDto> GetCurrentDutyAsync(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id)
                   ?? throw new InvalidOperationException($"User not found with ID : {id}");

        var login = await _db.LoginHistories.Include(l => l.Data)
            .FirstOrDefaultAsync(l => l.UserId == user.Id);

        if (login?.Data == null)
            return NotAvailableDuty();

        return ToDutyDto(login.Data);
    }

    public async Task<DutyResponseDto> GetPreviousDutyAsync(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id)
                   ?? throw new InvalidOperationException($"User not found with ID : {id}");

        var prev = await _db.PreviousDuties.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (prev == null)
            return NotAvailableDuty();

        return new DutyResponseDto
        {
            District = prev.District,
            Depo = prev.Depo,
            Village = prev.Village,
            BusType = prev.BusType,
            StartDate = prev.StartDate,
            EndDate = prev.EndDate,
            StartTime = prev.StartTime,
            EndTime = prev.EndTime
        };
    }

    private static UserResponseDto ToResponseDto(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        ContactNumber = user.ContactNumber,
        Category = user.Category.ToUpperInvariant(),
        District = user.District,
        Depo = user.Depo,
        CreatedDate = user.CreatedDate
    };

    private static DutyResponseDto ToDutyDto(Duty duty) => new()
    {
        District = duty.District,
        Depo = duty.Depo,
        Village = duty.Village,
        BusType = duty.BusType,
        StartDate = duty.StartDate,
        EndDate = duty.EndDate,
        StartTime = duty.StartTime,
        EndTime = duty.EndTime
    };

    private static DutyResponseDto NotAvailableDuty() => new()
    {
        District = "Not Available",
        Depo = "Not Available",
        Village = "Not Available",
        BusType = "Not Available",
        StartDate = "Not Available",
        EndDate = "Not Available",
        StartTime = "Not Available",
        EndTime = "Not Available"
    };
}