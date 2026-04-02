using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;

namespace APSRTC.Api.Services;

public interface IDutyService
{
    Task<DutyResponse> AssignDutyAsync(UserResponseDto user);
}

