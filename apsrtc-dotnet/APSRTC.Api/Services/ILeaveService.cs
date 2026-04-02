using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;

namespace APSRTC.Api.Services;

public interface ILeaveService
{
    Task<(int StatusCode, LeaveResponseDto Body)> HandleLeaveRequestAsync(Leave dto);
    Task<List<Leave>> GetPendingLeavesAsync();
    Task<string> UpdateLeaveStatusAsync(long id, string status);
}

