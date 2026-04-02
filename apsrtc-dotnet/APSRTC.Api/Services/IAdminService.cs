using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;

namespace APSRTC.Api.Services;

public interface IAdminService
{
    Task<List<UserResponseDto>> GetAllUsersAsync(string adminId);
    Task<UserResponseDto> AddUserAsync(UserRequestDto dto);
    Task<UserResponseDto> GetUserDetailsAsync(string id);
    Task<UserResponseDto> UpdateUserAsync(string id, BaseUserDto dto);
    Task DeleteUserAsync(string id);
    Task<List<UserResponseDto>> SearchUsersAsync(string keyword);

    Task<Duty> AddDutyAsync(Duty duty, string adminId);
    Task<List<Leave>> GetPendingLeavesAsync();
    Task<string> ApproveLeaveAsync(long id);
    Task<string> RejectLeaveAsync(long id);
}

