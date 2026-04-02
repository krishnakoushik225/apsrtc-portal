namespace APSRTC.Api.Models;

public sealed record AuthResponse(string Token, UserResponseDto User);

public sealed record DutyResponse(string Message, DutyResponseDto AssignedDuty, DutyResponseDto PrevDuty);

public sealed record UserResponse(AuthResponse AuthResponse, DutyResponse DutyResponse);