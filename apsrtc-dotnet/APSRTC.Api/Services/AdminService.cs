using APSRTC.Api.Data;
using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace APSRTC.Api.Services;

public sealed class AdminService : IAdminService
{
    private readonly AppDbContext _db;
    private readonly ILeaveService _leaveService;

    public AdminService(AppDbContext db, ILeaveService leaveService)
    {
        _db = db;
        _leaveService = leaveService;
    }

    public async Task<List<UserResponseDto>> GetAllUsersAsync(string adminId)
    {
        var admin = await _db.Users.FirstOrDefaultAsync(u => u.Id == adminId);
        if (admin == null)
            throw new InvalidOperationException("Admin not found with ID: " + adminId);

        var categories = new[] { "CONDUCTOR", "DRIVER" };

        var users = await _db.Users
            .Where(u => u.District == admin.District && u.Depo == admin.Depo && categories.Contains(u.Category) && u.Category != "ADMIN")
            .ToListAsync();

        return users.Select(ToDto).ToList();
    }

    public async Task<UserResponseDto> AddUserAsync(UserRequestDto dto)
    {
        await EnsureUserDoesNotExistAsync(dto.Id, dto.Email, dto.ContactNumber);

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
        return ToDto(user);
    }

    public async Task<UserResponseDto> GetUserDetailsAsync(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw new InvalidOperationException("User not found with id: " + id);
        return ToDto(user);
    }

    public async Task<UserResponseDto> UpdateUserAsync(string id, BaseUserDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw new InvalidOperationException("User not found with the ID: " + id);

        var newEmail = dto.Email;
        var newContact = dto.ContactNumber;

        if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == newEmail.ToLower()))
                throw new InvalidOperationException("Already an user exists with email : " + newEmail);
        }

        if (!string.Equals(user.ContactNumber, newContact, StringComparison.OrdinalIgnoreCase))
        {
            if (await _db.Users.AnyAsync(u => u.ContactNumber == newContact))
                throw new InvalidOperationException("Already user exists with the contact number : " + newContact);
        }

        user.Email = newEmail;
        user.ContactNumber = newContact;
        user.Name = dto.Name;

        await _db.SaveChangesAsync();
        return ToDto(user);
    }

    public async Task DeleteUserAsync(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw new InvalidOperationException("User not found with the ID: " + id);

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
    }

    public async Task<List<UserResponseDto>> SearchUsersAsync(string keyword)
    {
        var k = keyword.ToLowerInvariant();

        var users = await _db.Users
            .Where(u => u.Category != "ADMIN")
            .Where(u =>
                u.Id.ToLower().Contains(k) ||
                u.Name.ToLower().Contains(k) ||
                u.Category.ToLower().Contains(k) ||
                u.ContactNumber.ToLower().Contains(k) ||
                u.Email.ToLower().Contains(k))
            .ToListAsync();

        return users.Select(ToDto).ToList();
    }

    public async Task<Duty> AddDutyAsync(Duty duty, string adminId)
    {
        var admin = await _db.Users.FirstOrDefaultAsync(u => u.Id == adminId);
        if (admin == null)
            throw new InvalidOperationException("User not found with ID: " + adminId);

        bool exists = await _db.DutyDetails.AnyAsync(d =>
            d.District == duty.District &&
            d.Depo == duty.Depo &&
            d.Village == duty.Village &&
            d.BusType == duty.BusType &&
            d.StartDate == duty.StartDate &&
            d.EndDate == duty.EndDate &&
            d.StartTime == duty.StartTime &&
            d.EndTime == duty.EndTime);

        if (exists)
            throw new InvalidOperationException("Already duty exists with this details!");

        var created = new Duty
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

        _db.DutyDetails.Add(created);
        await _db.SaveChangesAsync();
        return created;
    }

    public async Task<List<Leave>> GetPendingLeavesAsync()
    {
        return await _leaveService.GetPendingLeavesAsync();
    }

    public async Task<string> ApproveLeaveAsync(long id)
    {
        return await _leaveService.UpdateLeaveStatusAsync(id, "APPROVED");
    }

    public async Task<string> RejectLeaveAsync(long id)
    {
        return await _leaveService.UpdateLeaveStatusAsync(id, "REJECTED");
    }

    private async Task EnsureUserDoesNotExistAsync(string id, string email, string contactNumber)
    {
        if (await _db.Users.AnyAsync(u => u.Id == id))
            throw new InvalidOperationException("Already an user exists with ID : " + id);

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower()))
            throw new InvalidOperationException("Already an user exists with email : " + email);

        if (await _db.Users.AnyAsync(u => u.ContactNumber == contactNumber))
            throw new InvalidOperationException("Already user exists with the contact number : " + contactNumber);
    }

    private static UserResponseDto ToDto(User user) => new()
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
}

